namespace VersionSidekick.Application.Worktrees;

/// <summary>Opens branches in folders of their own, which Git calls worktrees. Failures raise <see cref="GitException"/>.</summary>
public interface IWorktreeService
{
    /// <summary>A worktree needs an empty or new folder outside every repository. Only reads the disk.</summary>
    Task<FolderCheck> CheckFolderAsync(string folder, CancellationToken ct = default);

    /// <summary>
    /// Creates a branch that tracks nothing, and opens it in the folder. Starts from the current commit if <paramref name="start"/> is null.
    /// If it fails, the branch is removed again.
    /// </summary>
    Task AddNewBranchAsync(string repository, string folder, string name, Branch? start, CancellationToken ct = default);

    /// <summary>Opens a branch in the folder. For a remote branch, uses the matching local branch or creates one that tracks it.</summary>
    Task AddAsync(string repository, string folder, Branch branch, CancellationToken ct = default);

    /// <summary>
    /// Fails if removing the worktree would lose work, or is not possible now: <see cref="GitErrorKind.UncommittedChanges"/>,
    /// <see cref="GitErrorKind.NoBranch"/> or <see cref="GitErrorKind.FolderInUse"/>.
    /// </summary>
    Task CheckRemoveAsync(string folder, CancellationToken ct = default);

    /// <summary>Deletes the folder, ignored files included, after the same checks. Its branch stays.</summary>
    /// <param name="original">The repository that the worktree belongs to.</param>
    Task RemoveAsync(string original, string folder, CancellationToken ct = default);
}
