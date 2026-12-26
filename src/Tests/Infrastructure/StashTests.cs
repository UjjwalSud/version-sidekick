using static VersionSidekick.Tests.Common.TempRepositories;

namespace VersionSidekick.Tests.Infrastructure;

public sealed class StashTests : LiveServices
{
    [Fact]
    public async Task Save_view_apply_pop_and_drop()
    {
        var repo = await Temp.CreateAsync();
        await CommitFileAsync(repo, "a.txt", "old\n", "First");
        Assert.Empty(await Stashes.GetStashesAsync(repo));
        Write(repo, "a.txt", "new\n");
        Write(repo, "untracked.txt", "u\n");
        await Stashes.SaveStashAsync(repo, "my wörk: part 1", includeUntracked: true);
        Assert.Equal("old\n", ReadFile(repo, "a.txt"));
        Assert.False(File.Exists(Path.Combine(repo, "untracked.txt")));

        var stash = Assert.Single(await Stashes.GetStashesAsync(repo));
        Assert.Contains("my wörk: part 1", stash.Message);
        var diff = await Stashes.GetStashDiffAsync(repo, stash);
        Assert.Contains("-old\n+new", diff);
        Assert.Contains("+++ b/untracked.txt", diff);

        await Stashes.ApplyStashAsync(repo, stash, drop: false);
        Assert.Equal("new\n", ReadFile(repo, "a.txt"));
        Assert.Single(await Stashes.GetStashesAsync(repo));
        await Changes.DiscardAsync(repo, (await Repositories.GetStatusAsync(repo)).Unstaged);
        await Stashes.ApplyStashAsync(repo, stash, drop: true);
        Assert.Equal("u\n", ReadFile(repo, "untracked.txt"));
        Assert.Empty(await Stashes.GetStashesAsync(repo));
    }

    [Fact]
    public async Task The_right_stash_is_dropped_after_the_numbers_have_changed()
    {
        var repo = await Temp.CreateAsync();
        await CommitFileAsync(repo, "a.txt", "0", "First");
        Write(repo, "a.txt", "1");
        await Stashes.SaveStashAsync(repo, "first", includeUntracked: false);
        var first = (await Stashes.GetStashesAsync(repo))[0];
        Write(repo, "a.txt", "2");
        await GitAsync(repo, "stash", "push", "-m", "second"); // As if from another program.

        await Stashes.DropStashAsync(repo, first);
        Assert.Contains("second", Assert.Single(await Stashes.GetStashesAsync(repo)).Message);
        await FailsAsync(GitErrorKind.Other, () => Stashes.DropStashAsync(repo, first));
        Assert.Single(await Stashes.GetStashesAsync(repo));
    }

    [Fact]
    public async Task Conflicting_pop_keeps_the_stash()
    {
        var repo = await Temp.CreateAsync();
        await CommitFileAsync(repo, "a.txt", "0\n", "First");
        Write(repo, "a.txt", "stashed\n");
        await Stashes.SaveStashAsync(repo, "s", includeUntracked: true);
        var stash = (await Stashes.GetStashesAsync(repo))[0];
        await CommitFileAsync(repo, "a.txt", "committed\n", "Second");
        await FailsAsync(GitErrorKind.Conflict, () => Stashes.ApplyStashAsync(repo, stash, drop: true));
        Assert.Single((await Repositories.GetStatusAsync(repo)).Conflicted);
        Assert.Single(await Stashes.GetStashesAsync(repo));
    }
}
