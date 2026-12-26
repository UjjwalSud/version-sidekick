namespace MyGit.Infrastructure.Sync;

/// <summary>Exchange with the remote using the installed Git.</summary>
public class SyncService(GitRunner runner) : GitServiceBase(runner), ISyncService
{
    public Task FetchAsync(string repository, IProgress<string>? progress = null, CancellationToken ct = default) =>
        RunAsync(repository, ["fetch", "--progress"], progress: progress, ct: ct);

    public Task PullAsync(string repository, IProgress<string>? progress = null, CancellationToken ct = default) => throw Phase3();

    public Task PushAsync(string repository, IProgress<string>? progress = null, CancellationToken ct = default) =>
        RunAsync(repository, ["push", "--progress"], progress: progress, ct: ct);

    public Task PublishBranchAsync(string repository, string remote, IProgress<string>? progress = null, CancellationToken ct = default) => throw Phase3();

    public async Task<IReadOnlyList<Commit>> GetSyncCommitsAsync(string repository, SyncDirection direction, CancellationToken ct = default) =>
        CommitParser.Parse(await RunAsync(repository, CommitParser.LogCommand(direction == SyncDirection.Incoming ? "HEAD..@{upstream}" : "@{upstream}..HEAD"), ct: ct));

    public async Task<IReadOnlyList<FileChange>> GetSyncFilesAsync(string repository, SyncDirection direction, CancellationToken ct = default) =>
        FileChangeParser.Parse(await RunAsync(repository, [.. DiffCommand, "-M", "--name-status", "-z", SyncDiffRange(direction)], ct: ct));

    public Task<string> GetSyncFileDiffAsync(string repository, SyncDirection direction, FileChange file, CancellationToken ct = default) =>
        RunAsync(repository, [.. DiffCommand, "-M", SyncDiffRange(direction), "--", .. Paths(file)], ct: ct);

    /// <summary>Three dots compare against the common ancestor, so the other side's changes are left out.</summary>
    private static string SyncDiffRange(SyncDirection direction) =>
        direction == SyncDirection.Incoming ? "HEAD...@{upstream}" : "@{upstream}...HEAD";
}
