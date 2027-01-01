using System.Globalization;

namespace VersionSidekick.Presentation.Logs;

/// <summary>An entry of the application log.</summary>
/// <param name="hasDate">Whether the time includes the date, because the list has several days.</param>
public class LogEntryViewModel(LogEntry entry, bool hasDate)
{
    public LogEntry Entry { get; } = entry;

    public string Time { get; } = entry.Time.ToString(hasDate ? "yyyy-MM-dd HH:mm:ss" : "HH:mm:ss", CultureInfo.InvariantCulture);

    public string Severity { get; } = entry.Level.ToString();

    public string Operation => Entry.Operation;

    /// <summary>The message on one line. The details have all of it.</summary>
    public string Message { get; } = entry.Message.ReplaceLineEndings(" ");

    /// <summary>Read by screen readers.</summary>
    public string Summary => $"{Severity}, {Time}, {Operation}, {Message}";

    /// <summary>Everything that was recorded. The time is written the same way in every country, because it may go into a bug report.</summary>
    public string Details
    {
        get
        {
            List<string> lines =
            [
                $"Time:       {Entry.Time.ToString("yyyy-MM-dd HH:mm:ss.fff zzz", CultureInfo.InvariantCulture)}",
                $"Severity:   {Severity}",
                $"Operation:  {Entry.Operation}",
            ];
            if (Entry.ExceptionType is not null) lines.Add($"Exception:  {Entry.ExceptionType}");
            lines.AddRange([$"Version:    {Entry.Version}", "", Entry.Message]);
            if (Entry.StackTrace is not null) lines.AddRange(["", Entry.StackTrace]);
            return string.Join('\n', lines).ReplaceLineEndings();
        }
    }
}
