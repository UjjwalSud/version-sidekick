using Microsoft.Extensions.DependencyInjection;
using VersionSidekick.Infrastructure.Dummy.SampleData;
using VersionSidekick.Presentation.Common;
using VersionSidekick.Presentation.Shell;
using static VersionSidekick.Tests.Common.TempRepositories;

namespace VersionSidekick.Tests.Presentation;

/// <summary>Runs the same ViewModels against both providers.</summary>
public sealed class MainViewModelTests : IDisposable
{
    private readonly TempRepositories _temp = new();

    public void Dispose() => _temp.Dispose();

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Same_view_models_work_with_either_provider(bool dummy)
    {
        var (_, local, _) = await _temp.CreateWithRemoteAsync();
        await CommitFileAsync(local, "mine.txt", "x", "Outgoing");
        Write(local, "new.txt", "new\n");
        using var services = TestServices.Create(dummy);
        var main = services.GetRequiredService<MainViewModel>();
        Assert.False(main.Sync.FetchCommand.CanExecute(null));

        await main.Repositories.OpenAsync(dummy ? SampleRepositories.DefaultPath : local);
        Assert.Equal("Repository opened", main.Session.Notification);
        Assert.Equal("main", main.Session.BranchName);
        Assert.All(main.History.Review.Commits, c => Assert.True(DateTime.TryParse(c.Date, out _), c.Date));
        Assert.NotEmpty(main.Changes.Unstaged);
        Assert.NotEmpty(main.History.Review.Commits);
        Assert.NotEmpty(main.Branches.Local);
        Assert.Equal("Push (1)", main.Sync.PushText);
        Assert.True(main.Sync.FetchCommand.CanExecute(null));

        main.Changes.SelectedRow = main.Changes.Unstaged[^1];
        Assert.Same(main.Working, main.ActiveDocument);
        await WaitUntil(() => main.Changes.Diff.Content.Added > 0);

        await main.Changes.StageAllCommand.ExecuteAsync(null);
        Assert.Empty(main.Changes.Unstaged);
        Assert.False(main.Changes.CommitCommand.CanExecute(null));
        main.Changes.CommitMessage = "From the ViewModel";
        await main.Changes.CommitCommand.ExecuteAsync(null);
        Assert.Equal("Committed", main.Session.Notification);
        Assert.Equal("", main.Changes.CommitMessage);
        Assert.Equal("From the ViewModel", main.History.Review.Commits[0].Subject);
        Assert.Equal("Push (2)", main.Sync.PushText);

        // The sample repository has incoming commits, so its push is rejected first.
        await main.Sync.PushCommand.ExecuteAsync(null);
        Assert.Equal(dummy ? "The remote has newer commits. Pull first, then push again." : "Push completed", main.Session.Notification);
    }

    [Fact]
    public async Task Failure_is_explained_and_logged()
    {
        using var services = TestServices.Create(dummy: false);
        var main = services.GetRequiredService<MainViewModel>();
        await main.Repositories.OpenAsync(_temp.Root);
        Assert.Equal("This folder is not a Git repository.", main.Session.Message);
        Assert.True(main.Repositories.BrowseCommand.CanExecute(null));
        Assert.True(main.Output.Lines.Count >= 3);
    }

    private static async Task WaitUntil(Func<bool> condition)
    {
        for (var i = 0; i < 100 && !condition(); i++) await Task.Delay(50);
        Assert.True(condition());
    }
}
