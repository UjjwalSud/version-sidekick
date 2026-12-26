namespace MyGit.Infrastructure.Dummy.Conflicts;

/// <summary>Conflict resolution on the in-memory sample repositories.</summary>
public class DummyConflictService(SampleStore store) : DummyServiceBase(store), IConflictService
{
    public Task ResolveConflictAsync(string repository, FileChange file, ConflictSide side, CancellationToken ct = default) =>
        UpdateFilesAsync(repository, [file], staged: false, f => Restage(f, true), ct);

    public async Task AbortMergeAsync(string repository, CancellationToken ct = default)
    {
        await LocalAsync(ct);
        var repo = Find(repository);
        if (!repo.MergeInProgress) throw new GitException(GitErrorKind.Other, "fatal: There is no merge to abort (MERGE_HEAD missing).");
        repo.MergeInProgress = false;
        repo.Files.Clear();
    }
}
