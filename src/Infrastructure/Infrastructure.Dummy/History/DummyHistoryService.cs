namespace VersionSidekick.Infrastructure.Dummy.History;

/// <summary>Commit history on the in-memory sample repositories.</summary>
public class DummyHistoryService(SampleStore store) : DummyServiceBase(store), IHistoryService
{
    public async Task<IReadOnlyList<Commit>> GetCommitsAsync(string repository, int skip, int take, CancellationToken ct = default)
    {
        await LocalAsync(ct);
        return [.. Find(repository).Current.Commits.Skip(skip).Take(take).Select(c => c.Info)];
    }

    public async Task<IReadOnlyList<FileChange>> GetCommitFilesAsync(string repository, string commit, CancellationToken ct = default)
    {
        await LocalAsync(ct);
        return Changes(FindCommit(repository, commit).Files);
    }

    public async Task<string> GetCommitFileDiffAsync(string repository, string commit, FileChange file, CancellationToken ct = default)
    {
        await LocalAsync(ct);
        return Diff(FindCommit(repository, commit).Files, file);
    }

    public async Task<ImageVersions> GetCommitImagesAsync(string repository, string commit, FileChange file, CancellationToken ct = default)
    {
        await LocalAsync(ct);
        return Images(FindCommit(repository, commit).Files, file);
    }

    private SampleCommit FindCommit(string repository, string hash)
    {
        var repo = Find(repository);
        return repo.Locals.Concat(repo.Remotes).SelectMany(b => b.Commits).FirstOrDefault(c => c.Info.Hash == hash)
            ?? throw new GitException(GitErrorKind.Other, $"fatal: bad object {hash}");
    }
}
