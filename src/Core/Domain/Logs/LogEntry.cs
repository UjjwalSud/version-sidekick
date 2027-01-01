namespace VersionSidekick.Domain.Logs;

/// <summary>One line of the application log.</summary>
/// <param name="ExceptionType">Full name of the exception, or null if the entry is not about one.</param>
/// <param name="Version">The version of the app that wrote the entry.</param>
public record LogEntry(DateTimeOffset Time, LogLevel Level, string Operation, string? ExceptionType, string Message, string? StackTrace, string Version);
