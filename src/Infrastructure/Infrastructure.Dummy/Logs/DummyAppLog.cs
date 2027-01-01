using System.Collections.Concurrent;

namespace VersionSidekick.Infrastructure.Dummy.Logs;

/// <summary>A log that lasts until the app closes, because sample data is never saved.</summary>
public class DummyAppLog : IAppLog
{
    private const int Limit = 1_000;
    private readonly ConcurrentQueue<LogEntry> _entries = [];

    /// <summary>Oldest first.</summary>
    public IReadOnlyCollection<LogEntry> Entries => _entries;

    public void Write(LogLevel level, string operation, string message) => Add(level, operation, message, null);

    public void Write(LogLevel level, string operation, Exception error) => Add(level, operation, error.Message, error);

    public void Close()
    {
    }

    private void Add(LogLevel level, string operation, string message, Exception? error)
    {
        _entries.Enqueue(new LogEntry(DateTimeOffset.Now, level, operation, error?.GetType().FullName, message, error?.StackTrace, "Sample"));
        if (_entries.Count > Limit) _entries.TryDequeue(out _);
    }
}
