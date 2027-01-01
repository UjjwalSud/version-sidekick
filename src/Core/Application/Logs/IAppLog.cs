namespace VersionSidekick.Application.Logs;

/// <summary>
/// The application log, for finding out later what went wrong. It can be used from any thread, returns at once and never fails.
/// Never give it file contents, comparisons, commit messages, Git settings or environment variables.
/// </summary>
public interface IAppLog
{
    /// <param name="operation">What the app was doing, such as "git push".</param>
    void Write(LogLevel level, string operation, string message);

    /// <summary>Records an exception with its type and stack trace. The same exception is recorded only once.</summary>
    void Write(LogLevel level, string operation, Exception error);

    /// <summary>Waits a moment until everything is written. Call when the app ends; nothing can be written afterwards.</summary>
    void Close();
}
