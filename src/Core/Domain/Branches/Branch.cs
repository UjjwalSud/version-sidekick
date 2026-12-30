namespace VersionSidekick.Domain.Branches;

/// <summary>A branch. Remote branch names include the remote, such as "origin/main".</summary>
/// <param name="Folder">The folder that has the branch checked out, or null. Git allows only one.</param>
public record Branch(
    string Name,
    bool IsRemote,
    bool IsCurrent,
    string? Upstream,
    int Ahead,
    int Behind,
    string TipHash,
    string? Folder = null);
