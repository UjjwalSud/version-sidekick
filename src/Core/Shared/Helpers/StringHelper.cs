namespace VersionSidekick.Shared.Helpers;

public static class StringHelper
{
    /// <summary>Splits text into its first line and the rest, both trimmed.</summary>
    public static (string FirstLine, string Remainder) SplitFirstLine(string text)
    {
        var parts = text.Trim().Split('\n', 2);
        return (parts[0].Trim(), parts.Length > 1 ? parts[1].Trim() : "");
    }
}
