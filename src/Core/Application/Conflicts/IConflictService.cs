namespace VersionSidekick.Application.Conflicts;

/// <summary>
/// Resolves conflicts. Staging a file marks it resolved, and committing completes a merge. Failures raise <see cref="GitException"/>.
/// During a rebase, "ours" is the branch being rebased onto and "theirs" is the user's own commit.
/// </summary>
public interface IConflictService
{
    Task ResolveConflictAsync(string repository, FileChange file, ConflictSide side, CancellationToken ct = default);

    /// <summary>Goes on with a rebase, cherry-pick or revert after its conflicts are resolved.</summary>
    Task ContinueAsync(string repository, PausedOperation operation, CancellationToken ct = default);

    /// <summary>Stops the operation and returns to the state before it started.</summary>
    Task AbortAsync(string repository, PausedOperation operation, CancellationToken ct = default);
}
