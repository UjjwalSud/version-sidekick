using System.Collections.Concurrent;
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
/// A failure of the log must never disturb the app, so every error while writing is ignored.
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
        Converters = { new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false) },
        // An entry with a missing field is damaged.
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        // The file is never part of a web page, so characters such as + and ü can stay readable.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly TimeProvider _clock;
    private readonly ConditionalWeakTable<Exception, object> _recorded = [];
    private readonly ConcurrentDictionary<(string, string?, string), DateTimeOffset> _recent = [];
    private readonly Channel<Waiting> _queue = Channel.CreateBounded<Waiting>(
        new BoundedChannelOptions(QueueSize) { FullMode = BoundedChannelFullMode.DropWrite, SingleReader = true });
    private readonly Task _writing;
    private DateOnly _cleanedOn;

    /// <param name="folder">Created when the first entry is written.</param>
    public AppLog(string folder, TimeProvider? clock = null)
    {
        Folder = folder;
        _clock = clock ?? TimeProvider.System;
        _writing = Task.Run(WriteAllAsync);
    }

    public string Folder { get; }

    public void Write(LogLevel level, string operation, string message) => _queue.Writer.TryWrite(new(_clock.GetLocalNow(), level, operation, message, null));

    public void Write(LogLevel level, string operation, Exception error)
    {
        // A background task wraps the exception that stopped it.
        if (error is AggregateException { InnerExceptions: [var only] }) error = only;
        if (_recorded.TryAdd(error, _recorded)) _queue.Writer.TryWrite(new(_clock.GetLocalNow(), level, operation, null, error));
    }

    public Task<IReadOnlyList<DateOnly>> GetDaysAsync(CancellationToken ct = default) =>
        Task.Run<IReadOnlyList<DateOnly>>(() => [.. FindFiles().Select(f => f.Day).OrderDescending()], ct);

    public Task<IReadOnlyList<LogEntry>> ReadAsync(DateOnly day, LogLevel? level, int count, CancellationToken ct = default) => Task.Run<IReadOnlyList<LogEntry>>(() =>
    {
        // One line at a time, because a day can be large. Only the newest entries stay in memory.
        var newest = new Queue<LogEntry>();
        try
        {
            // This window or another one may write to the file, or delete it, meanwhile.
            using var reader = new StreamReader(new FileStream(GetFile(day), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
            while (reader.ReadLine() is { } line)
            {
                ct.ThrowIfCancellationRequested();
                if (Parse(line) is not { } entry || (level is not null && entry.Level != level)) continue;
                newest.Enqueue(entry);
                if (newest.Count > count) newest.Dequeue();
            }
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            // Nothing was written on that day, or the log was cleared.
        }
        return [.. newest.Reverse()];
    }, ct);

    public async Task<bool> ClearAsync()
    {
        // After clearing, an error that comes back is new to the user.
        _recent.Clear();
        return await Task.Run(async () =>
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    foreach (var (_, file) in FindFiles()) File.Delete(file);
                    return true;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    // Another window may be writing at this moment.
                    if (attempt == OpenTries) return false;
                    await Task.Delay(OpenWait);
                }
            }
        });
    }

    public void Close()
    {
        _queue.Writer.TryComplete();
        _writing.Wait(CloseWait);
    }

    private static LogEntry? Parse(string line)
    {
        try
        {
            return JsonSerializer.Deserialize<LogEntry>(line, Options);
        }
        catch (JsonException)
        {
            // The app was stopped while it wrote this line, or somebody edited the file.
            return null;
        }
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
            if ((entry.Time - time).Duration() >= RepeatTime) _recent.TryRemove(old, out var _);
        }
        return !_recent.TryAdd((entry.Operation, entry.ExceptionType, entry.Message), entry.Time);
    }

    private async Task AppendAsync(DateOnly day, IEnumerable<LogEntry> entries)
    {
        var lines = Encoding.UTF8.GetBytes(string.Concat(entries.Select(e => JsonSerializer.Serialize(e, Options) + "\n")));
        var file = GetFile(day);
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                Directory.CreateDirectory(Folder);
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

    private string GetFile(DateOnly day) => Path.Combine(Folder, day.ToString(DateFormat, CultureInfo.InvariantCulture) + Extension);

    /// <summary>The log files. Their name is a date; everything else in the folder is not part of the log.</summary>
    private List<(DateOnly Day, string File)> FindFiles()
    {
        List<(DateOnly, string)> files = [];
        if (!Directory.Exists(Folder)) return files;
        foreach (var file in Directory.EnumerateFiles(Folder, "*" + Extension))
        {
            if (DateOnly.TryParseExact(Path.GetFileNameWithoutExtension(file), DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)) files.Add((day, file));
        }
        return files;
    }

    /// <summary>Once a day.</summary>
    private void RemoveOldFiles()
    {
        var today = DateOnly.FromDateTime(_clock.GetLocalNow().DateTime);
        if (today == _cleanedOn) return;
        _cleanedOn = today;
        foreach (var (day, file) in FindFiles())
        {
            if (day >= today.AddDays(-DaysKept)) continue;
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
