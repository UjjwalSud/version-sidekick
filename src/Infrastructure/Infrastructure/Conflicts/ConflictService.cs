namespace MyGit.Infrastructure.Conflicts;

/// <summary>Conflict resolution using the installed Git.</summary>
public class ConflictService(GitRunner runner) : GitServiceBase(runner), IConflictService
{
    public Task ResolveConflictAsync(string repository, FileChange file, ConflictSide side, CancellationToken ct = default) => throw Phase3();
    public Task AbortMergeAsync(string repository, CancellationToken ct = default) => throw Phase3();
}
