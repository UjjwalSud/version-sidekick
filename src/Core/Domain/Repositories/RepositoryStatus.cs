namespace VersionSidekick.Domain.Repositories;

/// <summary>Upstream is null when there is nothing to compare with: none configured, deleted, or no local commits.</summary>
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
