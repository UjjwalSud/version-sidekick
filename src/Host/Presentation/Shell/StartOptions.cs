namespace VersionSidekick.Presentation.Shell;

/// <summary>What was asked for on the command line.</summary>
/// <param name="IsDummy">Run on sample data.</param>
/// <param name="Folder">The folder to open instead of the last repository, or null.</param>
public record StartOptions(bool IsDummy, string? Folder)
{
    public static StartOptions Parse(IReadOnlyList<string> args)
    {
        var folder = args.FirstOrDefault(a => !a.StartsWith("--", StringComparison.Ordinal));
        // Windows Explorer passes "D:\" for a drive, where the backslash turns the closing quote into part of the text.
        if (folder?.EndsWith('"') == true) folder = folder[..^1] + '\\';
        return new StartOptions(args.Contains("--dummy"), string.IsNullOrWhiteSpace(folder) ? null : Path.GetFullPath(folder));
    }
}
