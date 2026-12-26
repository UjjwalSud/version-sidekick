using static VersionSidekick.Tests.Common.TempRepositories;

namespace VersionSidekick.Tests.Infrastructure;

public sealed class ConflictTests : LiveServices
{
    [Theory]
    [InlineData(ConflictSide.Ours, "mine\n")]
    [InlineData(ConflictSide.Theirs, "theirs\n")]
    public async Task Merge_conflict_can_be_resolved_with_either_side(ConflictSide side, string expected)
    {
        var local = await DivergeAsync("shared.txt", "shared.txt");
        await FailsAsync(GitErrorKind.Conflict, () => Sync.PullAsync(local));
        var status = await Repositories.GetStatusAsync(local);
        Assert.Equal(PausedOperation.Merge, status.Operation);
        Assert.Contains("<<<<<<<", await Changes.GetFileDiffAsync(local, status.Conflicted[0], staged: false));

        await Conflicts.ResolveConflictAsync(local, status.Conflicted[0], side);
        await Changes.CommitAsync(local, "Merged");
        status = await Repositories.GetStatusAsync(local);
        Assert.Equal((PausedOperation.None, 0), (status.Operation, status.Conflicted.Count));
        Assert.Equal(expected, ReadFile(local, "shared.txt"));
    }

    [Fact]
    public async Task File_deleted_on_one_side_can_be_kept_or_deleted()
    {
        foreach (var side in Enum.GetValues<ConflictSide>())
        {
            var repo = await Temp.CreateAsync($"deleted-{side}");
            await CommitFileAsync(repo, "a.txt", "base\n", "Base");
            await GitAsync(repo, "switch", "-c", "deletes");
            await GitAsync(repo, "rm", "a.txt");
            await GitAsync(repo, "commit", "-m", "Delete");
            await GitAsync(repo, "switch", "main");
            await CommitFileAsync(repo, "a.txt", "edited\n", "Edit");
            await FailsAsync(GitErrorKind.Conflict, async () => await Branches.MergeAsync(repo, await FindAsync(repo, "deletes")));
            await Conflicts.ResolveConflictAsync(repo, new FileChange("a.txt", ChangeKind.Conflicted), side);
            Assert.Empty((await Repositories.GetStatusAsync(repo)).Conflicted);
            Assert.Equal(side == ConflictSide.Ours, File.Exists(Path.Combine(repo, "a.txt")));
        }
    }

    [Fact]
    public async Task Merge_can_be_aborted()
    {
        var local = await DivergeAsync("shared.txt", "shared.txt");
        await FailsAsync(GitErrorKind.Conflict, () => Sync.PullAsync(local));
        await Conflicts.AbortAsync(local, PausedOperation.Merge);
        Assert.Equal(PausedOperation.None, (await Repositories.GetStatusAsync(local)).Operation);
        Assert.Equal("mine\n", ReadFile(local, "shared.txt"));
    }

    [Theory]
    [InlineData(ConflictSide.Ours, "theirs\n", 0)]
    [InlineData(ConflictSide.Theirs, "mine\n", 1)]
    public async Task Paused_rebase_can_be_continued_or_aborted(ConflictSide side, string expected, int ahead)
    {
        var local = await DivergeAsync("shared.txt", "shared.txt");
        await GitAsync(local, "config", "pull.rebase", "true");
        await FailsAsync(GitErrorKind.Conflict, () => Sync.PullAsync(local));
        var status = await Repositories.GetStatusAsync(local);
        Assert.Equal((PausedOperation.Rebase, null), (status.Operation, status.Branch));
        await FailsAsync(GitErrorKind.Conflict, () => Conflicts.ContinueAsync(local, status.Operation));
        await Conflicts.AbortAsync(local, status.Operation);
        Assert.Equal("mine\n", ReadFile(local, "shared.txt"));
        Assert.Equal("main", (await Repositories.GetStatusAsync(local)).Branch);

        await FailsAsync(GitErrorKind.Conflict, () => Sync.PullAsync(local));
        await Conflicts.ResolveConflictAsync(local, status.Conflicted[0], side);
        await Conflicts.ContinueAsync(local, PausedOperation.Rebase);
        Assert.Equal(expected, ReadFile(local, "shared.txt"));
        Assert.Equal((ahead, 0), await CountsAsync(local));
        Assert.Equal(PausedOperation.None, (await Repositories.GetStatusAsync(local)).Operation);
    }

    [Theory]
    [InlineData("cherry-pick", PausedOperation.CherryPick)]
    [InlineData("revert", PausedOperation.Revert)]
    public async Task Operations_started_outside_the_app_can_be_finished(string command, PausedOperation operation)
    {
        var repo = await Temp.CreateAsync();
        await CommitFileAsync(repo, "a.txt", "1\n", "One");
        await CommitFileAsync(repo, "a.txt", "2\n", "Two");
        await CommitFileAsync(repo, "a.txt", "3\n", "Three");
        await Runner.RunAsync(repo, [command, "HEAD~1"]);
        var status = await Repositories.GetStatusAsync(repo);
        Assert.Equal(operation, status.Operation);
        await Conflicts.ResolveConflictAsync(repo, status.Conflicted[0], ConflictSide.Theirs);
        await Conflicts.ContinueAsync(repo, operation);
        Assert.Equal(PausedOperation.None, (await Repositories.GetStatusAsync(repo)).Operation);
        Assert.Equal(4, (await History.GetCommitsAsync(repo, 0, 10)).Count);
    }
}
