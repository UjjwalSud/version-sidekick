using System.Diagnostics;
using VersionSidekick.Infrastructure.Branches;
using VersionSidekick.Infrastructure.Changes;
using VersionSidekick.Infrastructure.Common;
using VersionSidekick.Infrastructure.History;
using VersionSidekick.Infrastructure.Repositories;
using VersionSidekick.Infrastructure.Sync;
using static VersionSidekick.Tests.Common.TempRepositories;

namespace VersionSidekick.Tests.Infrastructure;

public sealed class SyncTests : IDisposable
{
    private readonly TempRepositories _temp = new();
    private readonly RepositoryService _repositories = new(new GitRunner());
    private readonly ChangeService _changes = new(new GitRunner());
    private readonly BranchService _branches = new(new GitRunner());
    private readonly SyncService _sync = new(new GitRunner());

    public void Dispose() => _temp.Dispose();

    [Fact]
    public async Task Preview_shows_only_each_sides_own_changes()
    {
        var (_, local, other) = await _temp.CreateWithRemoteAsync();
        await CommitFileAsync(other, "théirs.txt", "from other\n", "Incoming change");
        await GitAsync(other, "push");
        await CommitFileAsync(local, "mine.txt", "from local\n", "Outgoing change");
        await _sync.FetchAsync(local);

        var status = await _repositories.GetStatusAsync(local);
        Assert.Equal(("origin/main", 1, 1), (status.Upstream, status.Ahead, status.Behind));

        Assert.Equal("Incoming change", Assert.Single(await _sync.GetSyncCommitsAsync(local, SyncDirection.Incoming)).Subject);
        var incoming = Assert.Single(await _sync.GetSyncFilesAsync(local, SyncDirection.Incoming));
        Assert.Equal(new FileChange("théirs.txt", ChangeKind.Added), incoming);
        var diff = await _sync.GetSyncFileDiffAsync(local, SyncDirection.Incoming, incoming);
        Assert.Contains("+++ b/théirs.txt", diff);
        Assert.Contains("+from other", diff);

        Assert.Equal("Outgoing change", Assert.Single(await _sync.GetSyncCommitsAsync(local, SyncDirection.Outgoing)).Subject);
        var outgoing = Assert.Single(await _sync.GetSyncFilesAsync(local, SyncDirection.Outgoing));
        Assert.Equal(new FileChange("mine.txt", ChangeKind.Added), outgoing);
        Assert.Contains("+from local", await _sync.GetSyncFileDiffAsync(local, SyncDirection.Outgoing, outgoing));
    }

    [Fact]
    public async Task Push_updates_the_remote_and_reports_a_rejection()
    {
        var (remote, local, other) = await _temp.CreateWithRemoteAsync();
        await CommitFileAsync(local, "mine.txt", "x", "Pushed");
        await _sync.PushAsync(local);
        Assert.Equal("Pushed", await GitAsync(remote, "log", "-1", "--format=%s", "main"));

        await CommitFileAsync(other, "late.txt", "x", "Too late");
        var error = await Assert.ThrowsAsync<GitException>(() => _sync.PushAsync(other));
        Assert.Equal(GitErrorKind.PushRejected, error.Kind);
    }

    [Fact]
    public async Task Branches_include_local_and_remote_with_tracking()
    {
        var (_, local, _) = await _temp.CreateWithRemoteAsync();
        await GitAsync(local, "branch", "feature/one");
        await GitAsync(local, "remote", "set-head", "origin", "main");
        await CommitFileAsync(local, "mine.txt", "x", "Ahead");

        var branches = await _branches.GetBranchesAsync(local);
        Assert.Equal(["feature/one", "main", "origin/main"], branches.Select(b => b.Name));
        var main = branches[1];
        Assert.Equal((true, "origin/main", 1, 0), (main.IsCurrent, main.Upstream, main.Ahead, main.Behind));
        Assert.True(branches[2].IsRemote);
    }

    [Fact]
    public async Task Missing_and_deleted_upstreams_are_reported()
    {
        var (_, local, _) = await _temp.CreateWithRemoteAsync();
        await GitAsync(local, "update-ref", "-d", "refs/remotes/origin/main");
        Assert.Null((await _repositories.GetStatusAsync(local)).Upstream);

        await GitAsync(local, "switch", "-c", "unpublished");
        Assert.Null((await _repositories.GetStatusAsync(local)).Upstream);
        var preview = await Assert.ThrowsAsync<GitException>(() => _sync.GetSyncCommitsAsync(local, SyncDirection.Incoming));
        Assert.Equal(GitErrorKind.NoUpstream, preview.Kind);
        var push = await Assert.ThrowsAsync<GitException>(() => _sync.PushAsync(local));
        Assert.Equal(GitErrorKind.NoUpstream, push.Kind);
    }

    [Fact]
    public async Task An_unpublished_branch_counts_the_commits_on_no_remote_branch()
    {
        var (_, local, _) = await _temp.CreateWithRemoteAsync();
        await GitAsync(local, "switch", "--no-track", "-c", "parent");
        await OutgoingIsAsync(local, null);
        await CommitFileAsync(local, "parent.txt", "x", "Parent work");
        await OutgoingIsAsync(local, null, "Parent work");

        // The parent branch is not published either, so its commit would be published too.
        await GitAsync(local, "switch", "-c", "child");
        await CommitFileAsync(local, "child.txt", "x", "Child work");
        await OutgoingIsAsync(local, null, "Child work", "Parent work");

        await _sync.PublishBranchAsync(local, "origin");
        await OutgoingIsAsync(local, "origin/child");
        await GitAsync(local, "switch", "parent");
        await OutgoingIsAsync(local, null);

        await GitAsync(local, "switch", "--detach", "main");
        await CommitFileAsync(local, "detached.txt", "x", "Detached work");
        Assert.Equal(0, (await _repositories.GetStatusAsync(local)).Ahead);
    }

    [Fact]
    public async Task Without_a_remote_nothing_is_outgoing()
    {
        var repo = await _temp.CreateAsync();
        Assert.Equal(0, (await _repositories.GetStatusAsync(repo)).Ahead);
        await CommitFileAsync(repo, "a.txt", "x", "First");
        Assert.Equal((null, 0), ((await _repositories.GetStatusAsync(repo)).Upstream, (await _repositories.GetStatusAsync(repo)).Ahead));
    }

    private async Task OutgoingIsAsync(string repository, string? upstream, params string[] subjects)
    {
        var status = await _repositories.GetStatusAsync(repository);
        Assert.Equal((upstream, subjects.Length, 0), (status.Upstream, status.Ahead, status.Behind));
        Assert.Equal(subjects, (await _sync.GetSyncCommitsAsync(repository, SyncDirection.Outgoing)).Select(c => c.Subject));
    }

    [Fact]
    public async Task Fetch_reports_progress_and_a_missing_remote()
    {
        var (_, local, other) = await _temp.CreateWithRemoteAsync();
        await CommitFileAsync(other, "new.txt", "x", "New");
        await GitAsync(other, "push");
        var progress = new ProgressList();
        await _sync.FetchAsync(local, progress);
        Assert.NotEmpty(progress.Lines);

        await GitAsync(local, "remote", "set-url", "origin", Path.Combine(_temp.Root, "nowhere.git"));
        var error = await Assert.ThrowsAsync<GitException>(() => _sync.FetchAsync(local));
        Assert.Equal(GitErrorKind.RemoteNotFound, error.Kind);
    }

    [Fact]
    public async Task A_stalled_fetch_can_be_cancelled()
    {
        var (_, local, _) = await _temp.CreateWithRemoteAsync();
        await GitAsync(local, "config", "remote.origin.uploadpack", "sleep 20; git-upload-pack");
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(1));

        var watch = Stopwatch.StartNew();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _sync.FetchAsync(local, ct: cancellation.Token));
        Assert.InRange(watch.Elapsed.TotalSeconds, 0.9, 10);

        await GitAsync(local, "config", "--unset", "remote.origin.uploadpack");
        await _sync.FetchAsync(local);
    }

    private sealed class ProgressList : IProgress<string>
    {
        public List<string> Lines { get; } = [];
        public void Report(string value) => Lines.Add(value);
    }
}
