using System.Diagnostics;
using static VersionSidekick.Tests.Common.TempRepositories;

namespace VersionSidekick.Tests.Infrastructure;

/// <summary>The window calls these services on its own thread, so they must never wait there.</summary>
public sealed class ResponsivenessTests : LiveServices
{
    /// <summary>An address reserved for examples. Windows looks for it for many seconds.</summary>
    private const string Unreachable = @"\\192.0.2.1\repos\demo";

    [Fact]
    public void A_computer_that_does_not_answer_never_holds_up_the_caller()
    {
        using var end = new CancellationTokenSource();
        var file = new FileChange("a.txt", ChangeKind.Untracked);
        var calls = new Func<Task>[]
        {
            () => Repositories.GetStatusAsync(Unreachable, end.Token),
            () => Repositories.OpenAsync(Unreachable, end.Token),
            () => Repositories.InitAsync(Unreachable, end.Token),
            () => Repositories.CloneAsync("https://example.invalid/demo.git", Unreachable, ct: end.Token),
            () => Sync.GetRemotesAsync(Unreachable, end.Token),
            () => History.GetCommitsAsync(Unreachable, 0, 1, end.Token),
            () => Branches.GetBranchesAsync(Unreachable, end.Token),
            () => Worktrees.CheckFolderAsync(Unreachable, end.Token),
        };
        var time = Stopwatch.StartNew();
        var tasks = calls.Select(c => c()).ToList();
        Assert.InRange(time.Elapsed, TimeSpan.Zero, TimeSpan.FromSeconds(2));
        end.Cancel();
        // They end later, in the background.
        foreach (var task in tasks) _ = task.ContinueWith(t => t.Exception, TaskScheduler.Default);
    }

    [Fact]
    public async Task A_program_that_a_hook_leaves_running_is_not_waited_for()
    {
        // It works in another folder, so that the repository can be deleted after the test.
        const string leaveRunning = "#!/bin/sh\n(cd / && sleep 15) &\n";
        var repo = await Temp.CreateAsync();
        Write(repo, "a.txt", "a");
        await GitAsync(repo, "add", "a.txt");

        Write(repo, ".git/hooks/pre-commit", leaveRunning + "echo 'Tests must pass' >&2\nexit 1\n");
        var time = Stopwatch.StartNew();
        var error = await Assert.ThrowsAsync<GitException>(() => Changes.CommitAsync(repo, "Refused"));
        Assert.Contains("Tests must pass", error.Message);
        Assert.InRange(time.Elapsed, TimeSpan.Zero, TimeSpan.FromSeconds(10));

        File.Delete(Path.Combine(repo, ".git", "hooks", "pre-commit"));
        Write(repo, ".git/hooks/post-commit", leaveRunning);
        time.Restart();
        await Changes.CommitAsync(repo, "Accepted");
        Assert.InRange(time.Elapsed, TimeSpan.Zero, TimeSpan.FromSeconds(10));
        Assert.Equal("Accepted", Assert.Single(await History.GetCommitsAsync(repo, 0, 5)).Subject);
    }

    [Fact]
    public async Task Only_the_start_of_a_very_long_comparison_is_read()
    {
        var repo = await Temp.CreateAsync();
        await CommitFileAsync(repo, "big.txt", "small\n", "First");
        var line = new string('ü', 99) + "\n";
        Write(repo, "big.txt", string.Concat(Enumerable.Repeat(line, 80_000)));
        Write(repo, "new.txt", string.Concat(Enumerable.Repeat(line, 80_000)));

        foreach (var file in (await Repositories.GetStatusAsync(repo)).Unstaged) Check(await Changes.GetFileDiffAsync(repo, file, staged: false));
        await GitAsync(repo, "add", "--all");
        Check(await Changes.GetFileDiffAsync(repo, new FileChange("big.txt", ChangeKind.Modified), staged: true));
        await GitAsync(repo, "commit", "-m", "Big");
        Check(await History.GetCommitFileDiffAsync(repo, "HEAD", new FileChange("big.txt", ChangeKind.Modified)));
        Assert.Empty(Directory.GetFiles(Path.Combine(repo, ".git"), "*.lock"));

        static void Check(string diff)
        {
            Assert.StartsWith("diff --git", diff);
            Assert.InRange(diff.Length, DiffLimits.MaxText + 1, DiffLimits.MaxText + 10_000);
        }
    }

    [Fact]
    public async Task Cancelling_leaves_no_error_behind()
    {
        var repo = await Temp.CreateAsync();
        var left = 0;
        EventHandler<UnobservedTaskExceptionEventArgs> count = (_, e) =>
        {
            var text = e.Exception.ToString();
            if (text.Contains("GitRunner") || text.Contains("StreamReader") || text.Contains("Process")) Interlocked.Increment(ref left);
        };
        TaskScheduler.UnobservedTaskException += count;
        for (var i = 0; i < 10; i++)
        {
            using var cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(40 + (10 * i)));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Runner.RunAsync(repo, ["-c", "alias.wait=!sleep 5", "wait"], ct: cancel.Token));
        }
        await Task.Delay(200);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        TaskScheduler.UnobservedTaskException -= count;
        Assert.Equal(0, left);
    }
}
