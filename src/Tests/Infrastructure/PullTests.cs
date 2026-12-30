using static VersionSidekick.Tests.Common.TempRepositories;

namespace VersionSidekick.Tests.Infrastructure;

public sealed class PullTests : LiveServices
{
    [Fact]
    public async Task Pull_merges_both_sides_when_nothing_is_configured()
    {
        var local = await DivergeAsync("mine.txt", "theirs.txt");
        await Sync.PullAsync(local);
        Assert.Equal(2, (await History.GetCommitsAsync(local, 0, 1))[0].Parents.Count);
        Assert.Equal((2, 0), await CountsAsync(local));
    }

    [Theory]
    [InlineData("pull.rebase", "true")]
    [InlineData("branch.main.rebase", "true")]
    public async Task Pull_rebases_when_the_user_configured_it(string name, string value)
    {
        var local = await DivergeAsync("mine.txt", "theirs.txt");
        await GitAsync(local, "config", name, value);
        await Sync.PullAsync(local);
        Assert.Equal(["Mine", "Theirs", "First"], (await History.GetCommitsAsync(local, 0, 5)).Select(c => c.Subject));
        Assert.Equal((1, 0), await CountsAsync(local));
    }

    [Fact]
    public async Task Pull_respects_fast_forward_only_and_uncommitted_changes()
    {
        var local = await DivergeAsync("mine.txt", "theirs.txt");
        await GitAsync(local, "config", "pull.ff", "only");
        await FailsAsync(GitErrorKind.Diverged, () => Sync.PullAsync(local));
        Assert.Equal((1, 1), await CountsAsync(local));

        await GitAsync(local, "config", "--unset", "pull.ff");
        await GitAsync(local, "config", "pull.rebase", "true");
        Write(local, "shared.txt", "my work");
        await FailsAsync(GitErrorKind.WouldOverwriteChanges, () => Sync.PullAsync(local));
        Assert.Equal("my work", ReadFile(local, "shared.txt"));
    }

    [Fact]
    public async Task Pull_forward_updates_a_branch_that_is_only_behind()
    {
        var (_, local, other) = await Temp.CreateWithRemoteAsync();
        await CommitFileAsync(local, "mine.txt", "x", "Mine");
        await GitAsync(local, "push");
        await GitAsync(other, "pull");
        Assert.Equal(PullOutcome.UpToDate, await Sync.PullForwardAsync(other));
        await CommitFileAsync(local, "theirs.txt", "x", "Theirs");
        await GitAsync(local, "push");

        // Uncommitted work in other files stays, whatever the user's settings for pulling are.
        await GitAsync(other, "config", "pull.rebase", "true");
        await GitAsync(other, "config", "merge.ff", "false");
        Write(other, "mine.txt", "my work");
        Assert.Equal(PullOutcome.Updated, await Sync.PullForwardAsync(other));
        Assert.Equal("my work", ReadFile(other, "mine.txt"));
        Assert.Equal("Theirs", (await History.GetCommitsAsync(other, 0, 1))[0].Subject);

        // Commits that are not pushed yet are no reason to stop.
        await CommitFileAsync(other, "own.txt", "x", "Own");
        Assert.Equal(PullOutcome.UpToDate, await Sync.PullForwardAsync(other));
    }

    [Theory]
    [InlineData("shared.txt")]
    [InlineData("theirs.txt")]
    public async Task Pull_forward_never_touches_changes_in_the_way(string file)
    {
        var (_, local, other) = await Temp.CreateWithRemoteAsync();
        await CommitFileAsync(other, "theirs.txt", "x", "Theirs");
        await CommitFileAsync(other, "shared.txt", "their version", "Shared");
        await GitAsync(other, "push");
        await GitAsync(local, "config", "merge.autostash", "true");
        await GitAsync(local, "config", "rebase.autostash", "true");
        Write(local, file, "my work");
        await FailsAsync(GitErrorKind.WouldOverwriteChanges, () => Sync.PullForwardAsync(local));
        Assert.Equal("my work", ReadFile(local, file));
        var status = await Repositories.GetStatusAsync(local);
        Assert.Equal((0, 2, 0), (status.Ahead, status.Behind, status.Conflicted.Count));
        Assert.Empty(await Stashes.GetStashesAsync(local));
    }

    [Fact]
    public async Task Pull_forward_leaves_everything_else_alone()
    {
        var local = await DivergeAsync("mine.txt", "theirs.txt");
        await GitAsync(local, "config", "pull.rebase", "true");
        Write(local, "shared.txt", "my work");
        Assert.Equal(PullOutcome.Diverged, await Sync.PullForwardAsync(local));
        Assert.Equal((1, 1), await CountsAsync(local));
        Assert.Equal("my work", ReadFile(local, "shared.txt"));

        // Not published, no branch, no remote, and no commits.
        await GitAsync(local, "switch", "--create", "topic", "--no-track");
        Assert.Equal(PullOutcome.NothingToPullFrom, await Sync.PullForwardAsync(local));
        await GitAsync(local, "switch", "--detach");
        Assert.Equal(PullOutcome.NothingToPullFrom, await Sync.PullForwardAsync(local));
        Assert.Equal(PullOutcome.NothingToPullFrom, await Sync.PullForwardAsync(await Temp.CreateAsync("empty")));
        await FailsAsync(GitErrorKind.NotARepository, () => Sync.PullForwardAsync(Directory.CreateDirectory(Path.Combine(local, "inside")).FullName));
    }

    [Fact]
    public async Task Publish_sets_the_upstream()
    {
        var (remote, local, _) = await Temp.CreateWithRemoteAsync();
        await Branches.CreateBranchAsync(local, "new/branch");
        Assert.Equal(["origin"], await Sync.GetRemotesAsync(local));
        await Sync.PublishBranchAsync(local, "origin");
        Assert.Equal("origin/new/branch", (await Repositories.GetStatusAsync(local)).Upstream);
        Assert.Contains("new/branch", await GitAsync(remote, "branch"));
    }

    [Fact]
    public async Task Push_refused_by_the_server_has_its_own_error()
    {
        var (remote, local, _) = await Temp.CreateWithRemoteAsync();
        Write(remote, "hooks/pre-receive", "#!/bin/sh\necho 'main is protected'\nexit 1\n");
        await CommitFileAsync(local, "a.txt", "a", "Mine");
        var error = await Assert.ThrowsAsync<GitException>(() => Sync.PushAsync(local));
        Assert.Equal(GitErrorKind.PushDeclined, error.Kind);
        Assert.Contains("main is protected", error.Message);
    }
}
