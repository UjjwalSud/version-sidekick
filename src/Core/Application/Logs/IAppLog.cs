namespace VersionSidekick.Application.Logs;

/// <summary>
/// The application log, for finding out later what went wrong. Writing can be done from any thread, returns at once and never fails.
/// Never give it file contents, comparisons, commit messages, Git settings or environment variables.
/// </summary>
public interface IAppLog
{
    /// <summary>The folder with the log files, or null if there are none because the log is only in memory.</summary>
    string? Folder { get; }

    /// <param name="operation">What the app was doing, such as "git push".</param>
    void Write(LogLevel level, string operation, string message);

    /// <summary>Records an exception with its type and stack trace. The same exception is recorded only once.</summary>
    void Write(LogLevel level, string operation, Exception error);

    /// <summary>The days that have entries, the newest first.</summary>
    Task<IReadOnlyList<DateOnly>> GetDaysAsync(CancellationToken ct = default);

    /// <summary>The newest entries of a day, the newest first. Fails with an <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/> if the file cannot be read.</summary>
    /// <param name="level">Only entries of this level, or all if null.</param>
    /// <param name="count">The most entries to return.</param>
    Task<IReadOnlyList<LogEntry>> ReadAsync(DateOnly day, LogLevel? level, int count, CancellationToken ct = default);

    /// <summary>Deletes the entries of all days, and nothing else. Returns false if some could not be deleted.</summary>
    Task<bool> ClearAsync();

    /// <summary>Waits a moment until everything is written. Call when the app ends; nothing can be written afterwards.</summary>
    void Close();
}
