namespace VersionSidekick.Domain.Repositories;

/// <summary>
/// Upstream is null when there is nothing to compare with: none configured, deleted, or no local commits.
/// Ahead then counts the commits that are on no remote branch, or is 0 if the repository has no remote.
/// </summary>
/// <param name="IsWorktree">Whether this folder is a second one of another repository.</param>
/// <param name="Original">For a worktree, the folder of that repository, or null if it is a bare one.</param>
public record RepositoryStatus(
    string? Branch,
    string? HeadCommit,
    string? Upstream,
    int Ahead,
    int Behind,
    PausedOperation Operation,
    IReadOnlyList<FileChange> Staged,
    IReadOnlyList<FileChange> Unstaged,
    IReadOnlyList<FileChange> Conflicted,
    bool IsWorktree = false,
    string? Original = null);
