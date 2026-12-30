namespace VersionSidekick.Application.Branches;

/// <summary>Works with local and remote branches. Failures raise <see cref="GitException"/>.</summary>
public interface IBranchService
{
    Task<IReadOnlyList<Branch>> GetBranchesAsync(string repository, CancellationToken ct = default);

    /// <summary>Creates a branch that tracks nothing, and switches to it unless <paramref name="checkout"/> is false.</summary>
    /// <param name="start">Where the branch starts, or null for the current commit.</param>
    Task CreateBranchAsync(string repository, string name, Branch? start = null, bool checkout = true, CancellationToken ct = default);

    /// <summary>Switches branch. For a remote branch, uses the matching local branch or creates one that tracks it.</summary>
    Task SwitchBranchAsync(string repository, Branch branch, CancellationToken ct = default);

    /// <summary>Without <paramref name="force"/>, fails with <see cref="GitErrorKind.BranchNotMerged"/> if commits would be lost.</summary>
    Task DeleteBranchAsync(string repository, Branch branch, bool force = false, CancellationToken ct = default);
    Task MergeAsync(string repository, Branch branch, CancellationToken ct = default);
}
