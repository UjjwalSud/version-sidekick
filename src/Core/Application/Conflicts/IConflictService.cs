namespace MyGit.Application.Conflicts;

/// <summary>Resolves merge conflicts. Staging a file marks it resolved; committing completes the merge. Failures raise <see cref="GitException"/>.</summary>
public interface IConflictService
{
    Task ResolveConflictAsync(string repository, FileChange file, ConflictSide side, CancellationToken ct = default);
    Task AbortMergeAsync(string repository, CancellationToken ct = default);
}
