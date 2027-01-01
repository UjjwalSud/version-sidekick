namespace VersionSidekick.Presentation.Logs;

/// <summary>One or more days that can be chosen in the application logs.</summary>
/// <param name="From">The first day.</param>
/// <param name="To">The last day, which is included.</param>
public record LogPeriodViewModel(string Title, DateOnly From, DateOnly To)
{
    public bool HasSeveralDays => From != To;

    /// <summary>The usual periods, and then every earlier day that has entries.</summary>
    public static IReadOnlyList<LogPeriodViewModel> Create(DateOnly today, IEnumerable<DateOnly> days)
    {
        var yesterday = today.AddDays(-1);
        return
        [
            new("Today", today, today), new("Yesterday", yesterday, yesterday),
            new("Last 7 days", today.AddDays(-6), today), new("All days", DateOnly.MinValue, DateOnly.MaxValue),
            .. days.Where(d => d < yesterday).Select(d => new LogPeriodViewModel(d.ToString("D"), d, d)),
        ];
    }
}
