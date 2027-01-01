using System.Diagnostics;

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
