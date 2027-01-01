namespace VersionSidekick.Infrastructure.Sync;

/// <summary>Exchange with the remote using the installed Git.</summary>
public class SyncService(GitRunner runner) : GitServiceBase(runner), ISyncService
{
    public Task FetchAsync(string repository, IProgress<string>? progress = null, CancellationToken ct = default) =>
        RunAsync(repository, ["fetch", "--progress"], progress: progress, ct: ct);

    /// <summary>Follows the user's Git settings, and merges if they do not say how to combine the two sides.</summary>
    public async Task PullAsync(string repository, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        var branch = (await Runner.RunAsync(repository, ["symbolic-ref", "--quiet", "--short", "HEAD"], ct: ct)).Output.Trim();
        var hasSetting = false;
        foreach (var name in new[] { $"branch.{branch}.rebase", "pull.rebase", "pull.ff" })
            hasSetting = hasSetting || await GetConfigAsync(repository, name, ct) is not null;
        string[] merge = hasSetting ? [] : ["--no-rebase"];
        await RunAsync(repository, ["pull", "--progress", "--no-edit", .. merge], progress: progress, ct: ct);
    }

    public async Task<PullOutcome> PullForwardAsync(string repository, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        await CheckRepositoryAsync(repository, ct);
        if (!await HasUpstreamAsync(repository, ct)) return PullOutcome.NothingToPullFrom;
        await FetchAsync(repository, progress, ct);
        // The fetch may have found that the branch was deleted on the remote.
        if (!await HasUpstreamAsync(repository, ct)) return PullOutcome.NothingToPullFrom;
        var before = await GetHeadAsync();
        try
        {
            // The user's own autostash setting could leave conflicts behind.
            await RunAsync(repository, ["merge", "--ff-only", "--no-autostash", "@{upstream}"]);
        }
        catch (GitException ex) when (ex.Kind == GitErrorKind.Diverged)
        {
            return PullOutcome.Diverged;
        }
        return await GetHeadAsync() == before ? PullOutcome.UpToDate : PullOutcome.Updated;

        async Task<string> GetHeadAsync() => (await Runner.RunAsync(repository, ["rev-parse", "--verify", "--quiet", "HEAD"])).Output;
    }

    public Task PushAsync(string repository, IProgress<string>? progress = null, CancellationToken ct = default) =>
        RunAsync(repository, ["push", "--progress"], progress: progress, ct: ct);

    public Task PublishBranchAsync(string repository, string remote, IProgress<string>? progress = null, CancellationToken ct = default) =>
        RunAsync(repository, ["push", "--progress", "--set-upstream", remote, "HEAD"], progress: progress, ct: ct);

    public async Task<IReadOnlyList<string>> GetRemotesAsync(string repository, CancellationToken ct = default)
    {
        await CheckRepositoryAsync(repository, ct);
        return await GetRemoteNamesAsync(repository, ct);
    }

    public async Task<IReadOnlyList<Commit>> GetSyncCommitsAsync(string repository, SyncDirection direction, CancellationToken ct = default)
    {
        string[] range = direction == SyncDirection.Incoming ? ["HEAD..@{upstream}"]
            : await HasUpstreamAsync(repository, ct) ? ["@{upstream}..HEAD"]
            : UnpublishedRange;
        return CommitParser.Parse(await RunAsync(repository, CommitParser.LogCommand([$"--max-count={ISyncService.MaxCommits}", .. range]), ct: ct));
    }

    public async Task<IReadOnlyList<FileChange>> GetSyncFilesAsync(string repository, SyncDirection direction, CancellationToken ct = default) =>
        FileChangeParser.Parse(await RunAsync(repository, [.. DiffCommand, "--name-status", "-z", SyncDiffRange(direction)], ct: ct));

    public Task<string> GetSyncFileDiffAsync(string repository, SyncDirection direction, FileChange file, CancellationToken ct = default) =>
        ReadDiffAsync(repository, [.. DiffCommand, SyncDiffRange(direction), "--", .. Paths(file)], ct);

    private async Task<bool> HasUpstreamAsync(string repository, CancellationToken ct) =>
        (await Runner.RunAsync(repository, ["rev-parse", "--verify", "--quiet", "@{upstream}^{commit}"], ct: ct)).ExitCode == 0;

    /// <summary>Three dots compare against the common ancestor, so the other side's changes are left out.</summary>
    private static string SyncDiffRange(SyncDirection direction) =>
        direction == SyncDirection.Incoming ? "HEAD...@{upstream}" : "@{upstream}...HEAD";
}
