namespace VersionSidekick.Infrastructure.Dummy.Repositories;

/// <summary>Repository operations on the in-memory sample repositories.</summary>
public class DummyRepositoryService(SampleStore store) : DummyServiceBase(store), IRepositoryService
{
    public async Task<string> OpenAsync(string path, CancellationToken ct = default)
    {
        await LocalAsync(ct);
        // The folder window shows real folders. One chosen there counts as a repository, so that opening and locating can be tried. It is never read or changed.
        if (Directory.Exists(path)) Store.TryAdd(path, SampleRepositories.Clean());
        Find(path);
        return path;
    }

    public async Task CloneAsync(string url, string directory, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        await NetworkAsync(null, "Receiving objects", progress, ct);
        if (!url.Contains('/')) throw new GitException(GitErrorKind.RemoteNotFound, $"fatal: repository '{url}' does not exist");
        AddRepository(directory, SampleRepositories.Clean());
    }

    public async Task InitAsync(string directory, CancellationToken ct = default)
    {
        await LocalAsync(ct);
        AddRepository(directory, SampleRepositories.Empty());
    }

    /// <summary>Finds every sample repository, whichever folder is chosen, because the sample folders do not exist.</summary>
    public async Task<IReadOnlyList<string>> FindRepositoriesAsync(string folder, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        await NetworkAsync(null, $"Searching {folder}", progress, ct);
        return [.. SampleRepositories.Create().Keys];
    }

    public Task<string> GetVersionAsync(CancellationToken ct = default) => Task.FromResult("git version (sample data)");

    public Task<GitIdentity> GetIdentityAsync(string repository, CancellationToken ct = default) =>
        Task.FromResult(new GitIdentity(UserName, "sample@example.com"));

    public async Task<RepositoryStatus> GetStatusAsync(string repository, CancellationToken ct = default)
    {
        await LocalAsync(ct);
        var repo = Find(repository);
        var upstream = repo.Current.Commits.Count > 0 ? repo.Upstream : null;
        return new RepositoryStatus(repo.Current.Name, repo.Current.Commits.FirstOrDefault()?.Info.Hash, upstream?.Name,
            repo.Outgoing.Count,
            upstream?.MissingFrom(repo.Current).Count ?? 0,
            repo.MergeInProgress ? PausedOperation.Merge : PausedOperation.None,
            Changes(repo.Files.Where(f => f.Staged)),
            Changes(repo.Files.Where(f => !f.Staged && f.Change.Kind != ChangeKind.Conflicted)),
            Changes(repo.Files.Where(f => f.Change.Kind == ChangeKind.Conflicted)),
            repo.Original is not null,
            repo.Original);
    }

    private void AddRepository(string directory, SampleRepository repo)
    {
        if (!Store.TryAdd(directory, repo))
            throw new GitException(GitErrorKind.Other, $"fatal: destination path '{directory}' already exists and is not an empty directory.");
    }
}
