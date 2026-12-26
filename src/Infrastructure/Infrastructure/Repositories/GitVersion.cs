using System.Text.RegularExpressions;

namespace VersionSidekick.Infrastructure.Repositories;

/// <summary>Checks that the installed Git has every command VersionSidekick uses.</summary>
public static partial class GitVersion
{
    /// <summary>The first version that can show untracked files in a stash.</summary>
    public static Version Minimum { get; } = new(2, 32);

    public static void Check(string text)
    {
        var match = Number().Match(text);
        if (match.Success && Version.Parse(match.Value) < Minimum)
            throw new GitException(GitErrorKind.UnsupportedGit, $"VersionSidekick needs Git {Minimum} or newer, but found: {text}");
    }

    [GeneratedRegex(@"\d+\.\d+")]
    private static partial Regex Number();
}
