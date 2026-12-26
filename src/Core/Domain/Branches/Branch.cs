namespace VersionSidekick.Domain.Branches;

/// <summary>A branch. Remote branch names include the remote, such as "origin/main".</summary>
public record Branch(
    string Name,
    bool IsRemote,
    bool IsCurrent,
    string? Upstream,
    int Ahead,
    int Behind,
    string TipHash);
