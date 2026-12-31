namespace VersionSidekick.Domain.Settings;

/// <summary>What VersionSidekick remembers between sessions. Holds no credentials.</summary>
public record AppSettings
{
    /// <summary>The name of the theme. Null in settings from before there was a choice of themes.</summary>
    public string? Theme { get; init; }

    /// <summary>Kept for versions of the app that know only a light and a dark theme.</summary>
    public bool IsDark { get; init; }

    public bool IsSideBySide { get; init; } = true;

    /// <summary>Shows uncommitted files in their folders instead of in one list.</summary>
    public bool IsChangesTree { get; init; } = true;

    /// <summary>Full path of the program that opens files, or null for the default.</summary>
    public string? Editor { get; init; }

    public double ExplorerWidth { get; init; } = 244;

    public double ChangesWidth { get; init; } = 288;

    public double OutputHeight { get; init; } = 108;

    public IReadOnlyList<string> RecentRepositories { get; init; } = [];

    /// <summary>The names of the user's folders for repositories, in their order. A repository's folder is its group.</summary>
    public IReadOnlyList<string> Folders { get; init; } = [];

    /// <summary>The user's repository list, or null if it was never set up.</summary>
    public IReadOnlyList<RegisteredRepository>? Repositories { get; init; }
}
