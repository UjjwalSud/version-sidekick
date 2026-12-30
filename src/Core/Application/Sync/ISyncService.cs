namespace VersionSidekick.Application.Sync;

/// <summary>Exchanges commits with the remote and previews them. Failures raise <see cref="GitException"/>.</summary>
public interface ISyncService
{
    /// <summary>The most commits a preview returns. The status has the full counts.</summary>
    const int MaxCommits = 1000;

    Task<IReadOnlyList<string>> GetRemotesAsync(string repository, CancellationToken ct = default);
    Task FetchAsync(string repository, IProgress<string>? progress = null, CancellationToken ct = default);
    Task PullAsync(string repository, IProgress<string>? progress = null, CancellationToken ct = default);

    /// <summary>
    /// Fetches, then moves the current branch forward if that is all it takes. Never merges or rebases, and never touches uncommitted changes.
    /// Only the fetch can be cancelled.
    /// </summary>
    Task<PullOutcome> PullForwardAsync(string repository, IProgress<string>? progress = null, CancellationToken ct = default);
    Task PushAsync(string repository, IProgress<string>? progress = null, CancellationToken ct = default);
    Task PublishBranchAsync(string repository, string remote, IProgress<string>? progress = null, CancellationToken ct = default);

    // Preview against the upstream as of the last fetch. Without an upstream, the outgoing commits are those on no remote branch.
    Task<IReadOnlyList<Commit>> GetSyncCommitsAsync(string repository, SyncDirection direction, CancellationToken ct = default);
    Task<IReadOnlyList<FileChange>> GetSyncFilesAsync(string repository, SyncDirection direction, CancellationToken ct = default);
    Task<string> GetSyncFileDiffAsync(string repository, SyncDirection direction, FileChange file, CancellationToken ct = default);
}
