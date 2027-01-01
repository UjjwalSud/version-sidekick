using System.Globalization;

namespace VersionSidekick.Infrastructure.Common;

/// <summary>Reads the dates of commits. Git stores whatever the program that made the commit wrote, also dates and time zones that do not exist.</summary>
public static class GitDate
{
    /// <param name="text">The date as <c>%aI</c> or <c>%cI</c>.</param>
    /// <param name="seconds">The same date as <c>%at</c> or <c>%ct</c>, used in UTC if the text is not a real date.</param>
    public static DateTimeOffset Parse(string text, string seconds)
    {
        if (DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, out var date)) return date;
        _ = long.TryParse(seconds, CultureInfo.InvariantCulture, out var unix);
        return DateTimeOffset.FromUnixTimeSeconds(Math.Clamp(unix, DateTimeOffset.MinValue.ToUnixTimeSeconds(), DateTimeOffset.MaxValue.ToUnixTimeSeconds()));
    }
}
