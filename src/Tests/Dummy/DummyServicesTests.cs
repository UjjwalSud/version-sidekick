using VersionSidekick.Infrastructure.Dummy.Branches;
using VersionSidekick.Infrastructure.Dummy.Changes;
using VersionSidekick.Infrastructure.Dummy.Common;
using VersionSidekick.Infrastructure.Dummy.Conflicts;
using VersionSidekick.Infrastructure.Dummy.History;
using VersionSidekick.Infrastructure.Dummy.Repositories;
using VersionSidekick.Infrastructure.Dummy.SampleData;
using VersionSidekick.Infrastructure.Dummy.Stashes;
using VersionSidekick.Infrastructure.Dummy.Sync;

namespace VersionSidekick.Tests.Dummy;

public class DummyServicesTests
{
    private const string Store = SampleRepositories.DefaultPath;
    private readonly DummyRepositoryService _repositories;
    private readonly DummyChangeService _changes;
    private readonly DummyHistoryService _history;
    private readonly DummyBranchService _branches;
    private readonly DummySyncService _sync;
    private readonly DummyStashService _stashes;
    private readonly DummyConflictService _conflicts;

    public DummyServicesTests()
    {
        var store = new SampleStore(simulateDelays: false);
        _repositories = new(store);
        _changes = new(store);
        _history = new(store);
        _branches = new(store);
        _sync = new(store);
        _stashes = new(store);
        _conflicts = new(store);
    }

    private static string Sample(string name) => new DummyRecentRepositories().GetAll().Single(p => p.EndsWith(name));

    private async Task AssertFailsAsync(GitErrorKind kind, Func<Task> action) =>
        Assert.Equal(kind, (await Assert.ThrowsAsync<GitException>(action)).Kind);

    private async Task<Branch> BranchAsync(string name) => (await _branches.GetBranchesAsync(Store)).Single(b => b.Name == name);

    [Fact]
    public async Task Every_recent_sample_opens_except_the_missing_one()
    {
        var paths = new DummyRecentRepositories().GetAll();
        foreach (var path in paths.SkipLast(1))
        {
            Assert.Equal(path, await _repositories.OpenAsync(path));
            await _repositories.GetStatusAsync(path);
            await _branches.GetBranchesAsync(path);
        }
        await AssertFailsAsync(GitErrorKind.FolderNotFound, () => _repositories.OpenAsync(paths[^1]));
    }

    [Fact]
    public void Recent_list_moves_reopened_entries_to_the_top()
    {
        var recent = new DummyRecentRepositories();
        var last = recent.GetAll()[^1];
        var count = recent.GetAll().Count;
        recent.Add(last.ToUpperInvariant());
        Assert.Equal(last, recent.GetAll()[0], ignoreCase: true);
        Assert.Equal(count, recent.GetAll().Count);
        recent.Remove(last);
        Assert.Equal(count - 1, recent.GetAll().Count);
    }

    [Fact]
    public async Task Committing_clears_staged_files_and_adds_to_history_and_outgoing()
    {
        var before = await _repositories.GetStatusAsync(Store);
        await _changes.StageAsync(Store, before.Unstaged);
        await _changes.CommitAsync(Store, "Subject\n\nBody");

        var after = await _repositories.GetStatusAsync(Store);
        Assert.Empty(after.Staged);
        Assert.Empty(after.Unstaged);
        Assert.Equal(before.Ahead + 1, after.Ahead);
        var commit = (await _history.GetCommitsAsync(Store, 0, 1))[0];
        Assert.Equal(("Subject", "Body"), (commit.Subject, commit.Body));
        var files = await _history.GetCommitFilesAsync(Store, commit.Hash);
        Assert.Equal(before.Staged.Count + before.Unstaged.Count, files.Count);
        Assert.NotEmpty(await _history.GetCommitFileDiffAsync(Store, commit.Hash, files[0]));
        await AssertFailsAsync(GitErrorKind.NothingToCommit, () => _changes.CommitAsync(Store, "Again"));
    }

    [Fact]
    public async Task Stage_unstage_discard_and_amend_change_the_status()
    {
        var file = (await _repositories.GetStatusAsync(Store)).Unstaged.Single(f => f.Kind == ChangeKind.Untracked);
        await _changes.StageAsync(Store, [file]);
        var staged = (await _repositories.GetStatusAsync(Store)).Staged.Single(f => f.Path == file.Path);
        Assert.Equal(ChangeKind.Added, staged.Kind);
        await _changes.UnstageAsync(Store, [staged]);
        Assert.Contains(file, (await _repositories.GetStatusAsync(Store)).Unstaged);
        await _changes.DiscardAsync(Store, [file]);
        Assert.DoesNotContain(file, (await _repositories.GetStatusAsync(Store)).Unstaged);

        var count = (await _history.GetCommitsAsync(Store, 0, 100)).Count;
        await _changes.CommitAsync(Store, "Amended", amend: true);
        var commits = await _history.GetCommitsAsync(Store, 0, 100);
        Assert.Equal((count, "Amended"), (commits.Count, commits[0].Subject));
    }

    [Fact]
    public async Task Push_is_rejected_until_incoming_commits_are_pulled()
    {
        Assert.Equal(3, (await _sync.GetSyncCommitsAsync(Store, SyncDirection.Incoming)).Count);
        await _sync.FetchAsync(Store);
        Assert.Equal(4, (await _sync.GetSyncCommitsAsync(Store, SyncDirection.Incoming)).Count);
        var files = await _sync.GetSyncFilesAsync(Store, SyncDirection.Incoming);
        Assert.NotEmpty(await _sync.GetSyncFileDiffAsync(Store, SyncDirection.Incoming, files[0]));

        await AssertFailsAsync(GitErrorKind.PushRejected, () => _sync.PushAsync(Store));
        await _sync.PullAsync(Store);
        await _sync.PushAsync(Store);
        var status = await _repositories.GetStatusAsync(Store);
        Assert.Equal((0, 0), (status.Ahead, status.Behind));
    }

    [Fact]
    public async Task Switching_to_a_remote_branch_creates_a_tracking_branch_once()
    {
        var remote = await BranchAsync("origin/feature/git-ui");
        await _branches.SwitchBranchAsync(Store, remote);
        var local = await BranchAsync("feature/git-ui");
        Assert.Equal((true, "origin/feature/git-ui"), (local.IsCurrent, local.Upstream));

        await _branches.SwitchBranchAsync(Store, await BranchAsync("main"));
        await _branches.SwitchBranchAsync(Store, remote);
        Assert.True((await BranchAsync("feature/git-ui")).IsCurrent);
    }

    [Fact]
    public async Task Branches_can_be_created_published_merged_and_deleted()
    {
        await AssertFailsAsync(GitErrorKind.WouldOverwriteChanges, async () => await _branches.SwitchBranchAsync(Store, await BranchAsync("fix/order-validation")));
        await AssertFailsAsync(GitErrorKind.BranchNotMerged, async () => await _branches.DeleteBranchAsync(Store, await BranchAsync("feature/qa-environment")));
        await _branches.MergeAsync(Store, await BranchAsync("feature/qa-environment"));
        await _branches.DeleteBranchAsync(Store, await BranchAsync("feature/qa-environment"));

        await _branches.CreateBranchAsync(Store, "waiting", await BranchAsync("origin/dev"), checkout: false);
        Assert.False((await BranchAsync("waiting")).IsCurrent);
        await _branches.CreateBranchAsync(Store, "new");
        await AssertFailsAsync(GitErrorKind.Other, () => _branches.CreateBranchAsync(Store, "new"));
        await AssertFailsAsync(GitErrorKind.NoUpstream, () => _sync.PushAsync(Store));
        await _sync.PublishBranchAsync(Store, "origin");
        Assert.Equal("origin/new", (await _repositories.GetStatusAsync(Store)).Upstream);
    }

    [Fact]
    public async Task Stashes_can_be_saved_applied_and_dropped()
    {
        await _stashes.SaveStashAsync(Store, "Mine", includeUntracked: true);
        Assert.Empty((await _repositories.GetStatusAsync(Store)).Unstaged);
        var stashes = await _stashes.GetStashesAsync(Store);
        Assert.Equal((2, "Mine"), (stashes.Count, stashes[0].Message));
        Assert.NotEmpty(await _stashes.GetStashDiffAsync(Store, stashes[0]));

        await _stashes.ApplyStashAsync(Store, stashes[0], drop: false);
        await AssertFailsAsync(GitErrorKind.WouldOverwriteChanges, () => _stashes.ApplyStashAsync(Store, stashes[0], drop: true));
        await _stashes.DropStashAsync(Store, stashes[0]);
        Assert.Single(await _stashes.GetStashesAsync(Store));
    }

    [Fact]
    public async Task Conflicts_must_be_resolved_before_the_merge_completes()
    {
        var path = Sample("merge-conflict");
        await AssertFailsAsync(GitErrorKind.Conflict, () => _changes.CommitAsync(path, "Merge"));
        foreach (var file in (await _repositories.GetStatusAsync(path)).Conflicted)
            await _conflicts.ResolveConflictAsync(path, file, ConflictSide.Ours);
        await _changes.CommitAsync(path, "Merge");
        Assert.False((await _repositories.GetStatusAsync(path)).Operation != PausedOperation.None);
    }

    [Fact]
    public async Task Merge_can_be_aborted()
    {
        var path = Sample("merge-conflict");
        await _conflicts.AbortAsync(path, PausedOperation.Merge);
        var status = await _repositories.GetStatusAsync(path);
        Assert.Equal(PausedOperation.None, status.Operation);
        Assert.Empty(status.Conflicted);
    }

    [Fact]
    public async Task Failing_remote_new_repository_clone_and_large_history_behave()
    {
        await AssertFailsAsync(GitErrorKind.Authentication, () => _sync.FetchAsync(Sample("failing-remote")));
        Assert.Empty(await _history.GetCommitsAsync(Sample("brand-new"), 0, 10));
        Assert.Equal(50, (await _history.GetCommitsAsync(Sample("large-history"), 4950, 100)).Count);

        await _repositories.InitAsync(@"C:\New");
        await _repositories.CloneAsync("https://example.com/a.git", @"C:\Cloned");
        Assert.NotEmpty(await _history.GetCommitsAsync(@"C:\Cloned", 0, 10));
        await AssertFailsAsync(GitErrorKind.Other, () => _repositories.InitAsync(@"C:\New"));
        await AssertFailsAsync(GitErrorKind.RemoteNotFound, () => _repositories.CloneAsync("nonsense", @"C:\Other"));
    }
}
