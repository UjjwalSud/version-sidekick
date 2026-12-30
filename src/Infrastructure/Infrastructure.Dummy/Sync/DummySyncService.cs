namespace VersionSidekick.Infrastructure.Dummy.Sync;

/// <summary>Exchange with the remote on the in-memory sample repositories.</summary>
public class DummySyncService(SampleStore store) : DummyServiceBase(store), ISyncService
{
    public async Task<IReadOnlyList<string>> GetRemotesAsync(string repository, CancellationToken ct = default)
    {
        await LocalAsync(ct);
        return Find(repository).HasRemote ? ["origin"] : [];
    }

    public async Task FetchAsync(string repository, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        var repo = Find(repository);
        await NetworkAsync(repo, "Receiving objects", progress, ct);
        repo.Remotes.Find(b => b.Name == "origin/main")?.Commits.InsertRange(0, repo.NotFetched);
        repo.NotFetched.Clear();
    }

    public async Task PullAsync(string repository, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        await FetchAsync(repository, progress, ct);
        var repo = Find(repository);
        Merge(repo, RequireUpstream(repo));
    }

    public async Task<PullOutcome> PullForwardAsync(string repository, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        var repo = Find(repository);
        if (repo.Upstream is not { } upstream) return PullOutcome.NothingToPullFrom;
        await FetchAsync(repository, progress, ct);
        if (upstream.MissingFrom(repo.Current).Count == 0) return PullOutcome.UpToDate;
        if (repo.Current.MissingFrom(upstream).Count > 0) return PullOutcome.Diverged;
        Merge(repo, upstream);
        return PullOutcome.Updated;
    }

    public async Task PushAsync(string repository, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        var repo = Find(repository);
        var upstream = RequireUpstream(repo);
        await NetworkAsync(repo, "Writing objects", progress, ct);
        if (upstream.MissingFrom(repo.Current).Count > 0 || (upstream.Name == "origin/main" && repo.NotFetched.Count > 0))
            throw new GitException(GitErrorKind.PushRejected, $"! [rejected] {repo.Current.Name} -> {repo.Current.Name} (fetch first)");
        upstream.Commits.Clear();
        upstream.Commits.AddRange(repo.Current.Commits);
    }

    public async Task PublishBranchAsync(string repository, string remote, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        var repo = Find(repository);
        if (repo.Current.Commits.Count == 0) throw new GitException(GitErrorKind.Other, $"error: src refspec {repo.Current.Name} does not match any");
        await NetworkAsync(repo, "Writing objects", progress, ct);
        var name = $"{remote}/{repo.Current.Name}";
        repo.Remotes.RemoveAll(b => b.Name == name);
        repo.Remotes.Add(new SampleBranch(name, repo.Current.Commits));
        repo.Current.Upstream = name;
    }

    public async Task<IReadOnlyList<Commit>> GetSyncCommitsAsync(string repository, SyncDirection direction, CancellationToken ct = default)
    {
        await LocalAsync(ct);
        return [.. SyncCommits(repository, direction).Select(c => c.Info)];
    }

    public async Task<IReadOnlyList<FileChange>> GetSyncFilesAsync(string repository, SyncDirection direction, CancellationToken ct = default)
    {
        await LocalAsync(ct);
        return Changes(SyncFiles(repository, direction));
    }

    public async Task<string> GetSyncFileDiffAsync(string repository, SyncDirection direction, FileChange file, CancellationToken ct = default)
    {
        await LocalAsync(ct);
        return Diff(SyncFiles(repository, direction), file);
    }

    private static SampleBranch RequireUpstream(SampleRepository repo) => repo.Upstream
        ?? throw new GitException(GitErrorKind.NoUpstream, $"fatal: The current branch {repo.Current.Name} has no upstream branch.");

    private List<SampleCommit> SyncCommits(string repository, SyncDirection direction)
    {
        var repo = Find(repository);
        return direction == SyncDirection.Incoming ? RequireUpstream(repo).MissingFrom(repo.Current) : repo.Outgoing;
    }

    private List<SampleFile> SyncFiles(string repository, SyncDirection direction) =>
        Combine(SyncCommits(repository, direction).AsEnumerable().Reverse().SelectMany(c => c.Files));
}
