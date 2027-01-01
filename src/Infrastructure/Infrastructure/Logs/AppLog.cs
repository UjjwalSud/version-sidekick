using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Channels;

namespace VersionSidekick.Infrastructure.Logs;

/// <summary>
/// Writes the log to one file per day, with one JSON object per line. Entries wait in a queue, and a background task adds them to the file.
/// A failure of the log must never disturb the app, so every error in this class is ignored.
/// </summary>
public class AppLog : IAppLog
{
    /// <summary>Today and this many days before are kept.</summary>
    public const int DaysKept = 30;

    private const string Extension = ".jsonl";
    private const string DateFormat = "yyyy-MM-dd";
    private const int QueueSize = 1_000;
    private const int OpenTries = 40;
    private static readonly TimeSpan OpenWait = TimeSpan.FromMilliseconds(25);
    private static readonly TimeSpan CloseWait = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan RepeatTime = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan DayCheck = TimeSpan.FromHours(1);
    private static readonly string Version = typeof(AppLog).Assembly.GetName().Version?.ToString(3) ?? "";
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() },
        // The file is never part of a web page, so characters such as + and ü can stay readable.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly string _folder;
    private readonly TimeProvider _clock;
    private readonly ConditionalWeakTable<Exception, object> _recorded = [];
    private readonly Dictionary<(string, string?, string), DateTimeOffset> _recent = [];
    private readonly Channel<Waiting> _queue = Channel.CreateBounded<Waiting>(
        new BoundedChannelOptions(QueueSize) { FullMode = BoundedChannelFullMode.DropWrite, SingleReader = true });
    private readonly Task _writing;
    private DateOnly _cleanedOn;

    /// <param name="folder">Created when the first entry is written.</param>
    public AppLog(string folder, TimeProvider? clock = null)
    {
        _folder = folder;
        _clock = clock ?? TimeProvider.System;
        _writing = Task.Run(WriteAllAsync);
    }

    public void Write(LogLevel level, string operation, string message) => _queue.Writer.TryWrite(new(_clock.GetLocalNow(), level, operation, message, null));

    public void Write(LogLevel level, string operation, Exception error)
    {
        // A background task wraps the exception that stopped it.
        if (error is AggregateException { InnerExceptions: [var only] }) error = only;
        if (_recorded.TryAdd(error, _recorded)) _queue.Writer.TryWrite(new(_clock.GetLocalNow(), level, operation, null, error));
    }

    public void Close()
    {
        _queue.Writer.TryComplete();
        _writing.Wait(CloseWait);
    }

    private async Task WriteAllAsync()
    {
        var isOpen = true;
        while (isOpen)
        {
            try
            {
                RemoveOldFiles();
                using var dayCheck = new CancellationTokenSource(DayCheck);
                isOpen = await _queue.Reader.WaitToReadAsync(dayCheck.Token);
                foreach (var day in TakeEntries().GroupBy(e => DateOnly.FromDateTime(e.Time.DateTime))) await AppendAsync(day.Key, day);
            }
            catch (Exception)
            {
                // Nothing was written for an hour, or the disk refused. The next entries are tried again.
            }
        }
    }

    private List<LogEntry> TakeEntries()
    {
        var entries = new List<LogEntry>();
        while (_queue.Reader.TryRead(out var waiting))
        {
            var (time, level, operation, message, error) = waiting;
            var entry = new LogEntry(time, level, LogCleaner.Clean(operation, LogCleaner.MaxMessage), error?.GetType().FullName,
                error is null ? LogCleaner.Clean(message!, LogCleaner.MaxMessage) : LogCleaner.GetMessage(error),
                error is null ? null : LogCleaner.GetStackTrace(error), Version);
            if (!IsRepeated(entry)) entries.Add(entry);
        }
        return entries;
    }

    /// <summary>An error that comes back all the time must not fill the disk.</summary>
    private bool IsRepeated(LogEntry entry)
    {
        foreach (var (old, time) in _recent)
        {
            if ((entry.Time - time).Duration() >= RepeatTime) _recent.Remove(old);
        }
        return !_recent.TryAdd((entry.Operation, entry.ExceptionType, entry.Message), entry.Time);
    }

    private async Task AppendAsync(DateOnly day, IEnumerable<LogEntry> entries)
    {
        var lines = Encoding.UTF8.GetBytes(string.Concat(entries.Select(e => JsonSerializer.Serialize(e, Options) + "\n")));
        var file = Path.Combine(_folder, day.ToString(DateFormat, CultureInfo.InvariantCulture) + Extension);
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                Directory.CreateDirectory(_folder);
                // Others may read meanwhile. Only one window can write at a time, so lines never mix.
                using var stream = new FileStream(file, FileMode.Append, FileAccess.Write, FileShare.Read, bufferSize: 0);
                stream.Write(lines);
                return;
            }
            catch (IOException) when (attempt < OpenTries)
            {
                await Task.Delay(OpenWait);
            }
        }
    }

    /// <summary>Once a day. Only deletes files whose name is a date, and leaves everything else in the folder alone.</summary>
    private void RemoveOldFiles()
    {
        var today = DateOnly.FromDateTime(_clock.GetLocalNow().DateTime);
        if (today == _cleanedOn) return;
        _cleanedOn = today;
        if (!Directory.Exists(_folder)) return;
        foreach (var file in Directory.EnumerateFiles(_folder, "*" + Extension))
        {
            if (!DateOnly.TryParseExact(Path.GetFileNameWithoutExtension(file), DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                || date >= today.AddDays(-DaysKept)) continue;
            try
            {
                File.Delete(file);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Tried again tomorrow, or at the next start.
            }
        }
    }

    private sealed record Waiting(DateTimeOffset Time, LogLevel Level, string Operation, string? Message, Exception? Error);
}
