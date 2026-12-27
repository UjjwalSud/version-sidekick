namespace VersionSidekick.Domain.Repositories;

/// <summary>
/// Upstream is null when there is nothing to compare with: none configured, deleted, or no local commits.
/// Ahead then counts the commits that are on no remote branch, or is 0 if the repository has no remote.
/// </summary>
public record RepositoryStatus(
    string? Branch,
    string? HeadCommit,
    string? Upstream,
    int Ahead,
    int Behind,
    PausedOperation Operation,
    IReadOnlyList<FileChange> Staged,
    IReadOnlyList<FileChange> Unstaged,
    IReadOnlyList<FileChange> Conflicted);
