using static VersionSidekick.Tests.Common.TempRepositories;

namespace VersionSidekick.Tests.Infrastructure;

public sealed class BranchTests : LiveServices
{
    [Fact]
    public async Task Create_switch_merge_and_delete()
    {
        var repo = await Temp.CreateAsync();
        await CommitFileAsync(repo, "a.txt", "a", "First");
        await Branches.CreateBranchAsync(repo, "feature/ünï");
        Assert.Equal("feature/ünï", (await Repositories.GetStatusAsync(repo)).Branch);
        await CommitFileAsync(repo, "b.txt", "b", "Work");
        await Branches.SwitchBranchAsync(repo, await FindAsync(repo, "main"));

        var feature = await FindAsync(repo, "feature/ünï");
        await FailsAsync(GitErrorKind.BranchNotMerged, () => Branches.DeleteBranchAsync(repo, feature));
        await Branches.MergeAsync(repo, feature);
        Assert.Equal("b", ReadFile(repo, "b.txt"));
        await Branches.DeleteBranchAsync(repo, feature);
        Assert.Equal("main", Assert.Single(await Branches.GetBranchesAsync(repo)).Name);

        await Branches.CreateBranchAsync(repo, "lost");
        await CommitFileAsync(repo, "c.txt", "c", "Unmerged");
        await Branches.SwitchBranchAsync(repo, await FindAsync(repo, "main"));
        await Branches.DeleteBranchAsync(repo, await FindAsync(repo, "lost"), force: true);
        Assert.Single(await Branches.GetBranchesAsync(repo));

        foreach (var name in new[] { "bad name", "-x", "main" }) await FailsAsync(GitErrorKind.Other, () => Branches.CreateBranchAsync(repo, name));
    }

    [Fact]
    public async Task A_branch_can_start_anywhere_and_wait_to_be_checked_out()
    {
        var (_, local, other) = await Temp.CreateWithRemoteAsync();
        await CommitFileAsync(other, "theirs.txt", "x", "Theirs");
        await GitAsync(other, "push");
        await Sync.FetchAsync(local);
        await GitAsync(local, "config", "branch.autoSetupMerge", "always");
        await GitAsync(local, "tag", "origin/main", "main");
        var remote = await FindAsync(local, "origin/main");
        Write(local, "mine.txt", "x");

        await Branches.CreateBranchAsync(local, "waiting", remote, checkout: false);
        await Branches.CreateBranchAsync(local, "here", checkout: false);
        Assert.Equal("main", (await Repositories.GetStatusAsync(local)).Branch);
        await Branches.CreateBranchAsync(local, "open", remote);
        Assert.Equal("open", (await Repositories.GetStatusAsync(local)).Branch);
        foreach (var (name, tip) in new[] { ("waiting", remote), ("here", await FindAsync(local, "main")), ("open", remote) })
            Assert.Equal((null, tip.TipHash), ((await FindAsync(local, name)).Upstream, (await FindAsync(local, name)).TipHash));
        Assert.Equal("x", ReadFile(local, "mine.txt"));

        // A start that would overwrite changes leaves everything as it was.
        Write(local, "theirs.txt", "my work");
        await FailsAsync(GitErrorKind.WouldOverwriteChanges, async () => await Branches.CreateBranchAsync(local, "failed", await FindAsync(local, "main")));
        Assert.Equal(("open", "my work"), ((await Repositories.GetStatusAsync(local)).Branch, ReadFile(local, "theirs.txt")));
        Assert.DoesNotContain(await Branches.GetBranchesAsync(local), b => b.Name == "failed");

        // Before the first commit.
        var empty = await Temp.CreateAsync("empty");
        await Branches.CreateBranchAsync(empty, "first");
        Assert.Equal("first", (await Repositories.GetStatusAsync(empty)).Branch);
    }

    [Fact]
    public async Task Remote_branch_gets_a_tracking_branch_or_reuses_the_local_one()
    {
        var (_, local, other) = await Temp.CreateWithRemoteAsync();
        await GitAsync(other, "switch", "-c", "team/work");
        await CommitFileAsync(other, "work.txt", "w", "Work");
        await GitAsync(other, "push", "-u", "origin", "team/work");
        await Sync.FetchAsync(local);
        // A tag with the same name must not confuse Git.
        await GitAsync(local, "tag", "team/work", "main");

        var remote = await FindAsync(local, "origin/team/work");
        await Branches.SwitchBranchAsync(local, remote);
        var status = await Repositories.GetStatusAsync(local);
        Assert.Equal(("team/work", "origin/team/work"), (status.Branch, status.Upstream));
        Assert.Equal("w", ReadFile(local, "work.txt"));

        await GitAsync(local, "switch", "main");
        await Branches.SwitchBranchAsync(local, remote);
        Assert.Equal("team/work", (await Repositories.GetStatusAsync(local)).Branch);

        await GitAsync(local, "switch", "main");
        await Branches.MergeAsync(local, remote);
        Assert.Equal("w", ReadFile(local, "work.txt"));
    }

    [Fact]
    public async Task Remote_branch_can_be_deleted_even_if_the_remote_name_has_a_slash()
    {
        var (remote, local, _) = await Temp.CreateWithRemoteAsync();
        await GitAsync(local, "remote", "rename", "origin", "my/remote");
        await GitAsync(local, "push", "my/remote", "main:old/branch");
        await Sync.FetchAsync(local);
        await Branches.DeleteBranchAsync(local, await FindAsync(local, "my/remote/old/branch"));
        Assert.Equal("main", await GitAsync(remote, "branch", "--format=%(refname:short)"));
        await Branches.SwitchBranchAsync(local, await FindAsync(local, "my/remote/main"));
        Assert.Equal("main", (await Repositories.GetStatusAsync(local)).Branch);
    }

    [Fact]
    public async Task Switch_never_overwrites_uncommitted_changes()
    {
        var repo = await Temp.CreateAsync();
        await CommitFileAsync(repo, "a.txt", "one", "First");
        await Branches.CreateBranchAsync(repo, "other");
        await CommitFileAsync(repo, "a.txt", "two", "Second");
        Write(repo, "a.txt", "my work");
        await FailsAsync(GitErrorKind.WouldOverwriteChanges, async () => await Branches.SwitchBranchAsync(repo, await FindAsync(repo, "main")));
        Assert.Equal("my work", ReadFile(repo, "a.txt"));
    }
}
