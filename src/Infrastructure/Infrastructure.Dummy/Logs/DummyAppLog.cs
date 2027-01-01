using System.Collections.Concurrent;

namespace VersionSidekick.Infrastructure.Dummy.Logs;

/// <summary>A log that lasts until the app closes, because sample data is never saved.</summary>
/// <param name="entries">What the log contains at the start, oldest first.</param>
public class DummyAppLog(IEnumerable<LogEntry> entries) : IAppLog
{
    private const int Limit = 1_000;
    private readonly ConcurrentQueue<LogEntry> _entries = new(entries);

    /// <summary>Oldest first.</summary>
    public IReadOnlyCollection<LogEntry> Entries => _entries;

    public string? Folder => null;

    public void Write(LogLevel level, string operation, string message) => Add(level, operation, message, null);

    public void Write(LogLevel level, string operation, Exception error) => Add(level, operation, error.Message, error);

    public Task<IReadOnlyList<DateOnly>> GetDaysAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<DateOnly>>([.. _entries.Select(GetDay).Distinct().OrderDescending()]);

    public Task<IReadOnlyList<LogEntry>> ReadAsync(DateOnly day, LogLevel? level, int count, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<LogEntry>>([.. _entries.Where(e => GetDay(e) == day && (level is null || e.Level == level)).Reverse().Take(count)]);

    public Task<bool> ClearAsync()
    {
        _entries.Clear();
        return Task.FromResult(true);
    }

    public void Close()
    {
    }

    private static DateOnly GetDay(LogEntry entry) => DateOnly.FromDateTime(entry.Time.DateTime);

    private void Add(LogLevel level, string operation, string message, Exception? error)
    {
        _entries.Enqueue(new LogEntry(DateTimeOffset.Now, level, operation, error?.GetType().FullName, message, error?.StackTrace, "Sample"));
        if (_entries.Count > Limit) _entries.TryDequeue(out _);
    }
}
