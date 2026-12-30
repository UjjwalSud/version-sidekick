namespace VersionSidekick.Infrastructure.Dummy.Changes;

/// <summary>Operations on uncommitted changes on the in-memory sample repositories.</summary>
public class DummyChangeService(SampleStore store) : DummyServiceBase(store), IChangeService
{
    public async Task<string> GetFileDiffAsync(string repository, FileChange file, bool staged, CancellationToken ct = default)
    {
        await LocalAsync(ct);
        return Diff(Find(repository).Files.Where(f => f.Staged == staged), file);
    }

    public async Task<ImageVersions> GetImagesAsync(string repository, FileChange file, bool staged, CancellationToken ct = default)
    {
        await LocalAsync(ct);
        return Images(Find(repository).Files.Where(f => f.Staged == staged), file);
    }

    public Task StageAsync(string repository, IReadOnlyList<FileChange> files, CancellationToken ct = default) =>
        UpdateFilesAsync(repository, files, staged: false, f => Restage(f, true), ct);

    public Task UnstageAsync(string repository, IReadOnlyList<FileChange> files, CancellationToken ct = default) =>
        UpdateFilesAsync(repository, files, staged: true, f => Restage(f, false), ct);

    public Task DiscardAsync(string repository, IReadOnlyList<FileChange> files, CancellationToken ct = default) =>
        UpdateFilesAsync(repository, files, staged: false, _ => null, ct);

    public async Task CommitAsync(string repository, string message, bool amend = false, CancellationToken ct = default)
    {
        await LocalAsync(ct);
        var repo = Find(repository);
        if (repo.Files.Exists(f => f.Change.Kind == ChangeKind.Conflicted))
            throw new GitException(GitErrorKind.Conflict, "error: Committing is not possible because you have unmerged files.");

        var staged = repo.Files.Where(f => f.Staged).ToList();
        if (staged.Count == 0 && !amend && !repo.MergeInProgress)
            throw new GitException(GitErrorKind.NothingToCommit, "nothing to commit, working tree clean");

        var commits = repo.Current.Commits;
        if (amend)
        {
            if (commits.Count == 0) throw new GitException(GitErrorKind.Other, "fatal: You have nothing to amend.");
            staged = Combine([.. commits[0].Files, .. staged]);
            commits.RemoveAt(0);
        }

        AddCommit(repo, message, staged);
        repo.Files.RemoveAll(f => f.Staged);
        repo.MergeInProgress = false;
    }
}
