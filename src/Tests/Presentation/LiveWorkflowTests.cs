using Microsoft.Extensions.DependencyInjection;
using VersionSidekick.Presentation.Common;
using VersionSidekick.Presentation.Diffs;
using VersionSidekick.Presentation.Output;
using VersionSidekick.Presentation.Shell;
using static VersionSidekick.Tests.Common.TempRepositories;

namespace VersionSidekick.Tests.Presentation;

/// <summary>End to end: the real ViewModels on real, temporary repositories.</summary>
public sealed class LiveWorkflowTests : IDisposable
{
    private readonly TempRepositories _temp = new();
    private readonly FakeDesktop _desktop = new();

    public void Dispose() => _temp.Dispose();

    [Fact]
    public async Task Clone_branch_commit_publish_stash_and_delete()
    {
        var (remote, _, _) = await _temp.CreateWithRemoteAsync();
        using var services = Create();
        var main = services.GetRequiredService<MainViewModel>();
        await main.StartAsync();
        Assert.Same(main.Repositories, main.ActiveDocument);

        (_desktop.Input, _desktop.Folder) = (remote, _temp.Root);
        Directory.CreateDirectory(Path.Combine(_temp.Root, "work"));
        _desktop.Folder = Path.Combine(_temp.Root, "work");
        await main.Repositories.CloneCommand.ExecuteAsync(null);
        var repo = Path.Combine(_temp.Root, "work", "remote");
        Assert.Equal((repo, "main"), (main.Session.Repository, main.Session.BranchName));

        _desktop.Input = "topic";
        await main.Branches.CreateCommand.ExecuteAsync(null);
        Write(repo, "topic.txt", "t\n");
        await main.ActivatedCommand.ExecuteAsync(null); // Coming back to the window shows the new file.
        await Assert.Single(main.Changes.Unstaged).StageCommand.ExecuteAsync(null);
        main.Changes.CommitMessage = "Topic work";
        await main.Changes.CommitCommand.ExecuteAsync(null);
        Assert.Equal(("Publish (1)", "Outgoing (1)", true), (main.Sync.PushText, main.Sync.OutgoingText, main.Sync.IsPushOffered));
        Assert.Equal((false, true, true, true), (main.Sync.HasIncoming, main.Sync.HasOutgoing, main.Sync.HasCounts, main.Changes.HasCounts));
        Assert.Equal("topic is not published yet. 1 commit to publish.", main.Sync.StatusText);
        Assert.Equal("Not published · ↑ 1", main.Changes.SyncText);
        main.Sync.IsOutgoing = true;
        Assert.Equal("Topic work", Assert.Single(main.Sync.Review.Commits).Subject);
        main.Sync.IsIncoming = true;
        Assert.Equal("Topic work", Assert.Single(main.History.Review.Commits, c => c.IsUnpushed).Subject);
        await main.Sync.PushCommand.ExecuteAsync(null);
        Assert.False(main.History.Review.HasUnpushed);
        Assert.DoesNotContain(main.History.Review.Commits, c => c.IsUnpushed);
        Assert.Equal(("Push", "Outgoing (0)", false), (main.Sync.PushText, main.Sync.OutgoingText, main.Sync.IsPushOffered));
        Assert.Equal("Branch published", main.Session.Notification);
        Assert.False(main.Sync.HasOutgoing || main.Sync.HasCounts || main.Changes.HasCounts);

        Write(repo, "topic.txt", "changed\n");
        await main.RefreshCommand.ExecuteAsync(null);
        await main.Stashes.SaveCommand.ExecuteAsync(null);
        Assert.Equal(0, main.Changes.Count);
        await WaitUntil(() => main.Stashes.Diff.Content.Added == 1);
        await main.Stashes.Stashes[0].PopCommand.ExecuteAsync(null);
        await main.Changes.Unstaged[0].DiscardCommand.ExecuteAsync(null);
        Assert.Equal("t\n", File.ReadAllText(Path.Combine(repo, "topic.txt")));

        await main.Branches.Local.Single(b => b.Name == "main").SwitchCommand.ExecuteAsync(null);
        await main.Branches.Local.Single(b => b.Name == "topic").MergeCommand.ExecuteAsync(null);
        await main.Branches.Local.Single(b => b.Name == "topic").DeleteCommand.ExecuteAsync(null);
        await main.Branches.Remote.Single(b => b.Name == "origin/topic").DeleteCommand.ExecuteAsync(null);
        Assert.Equal(["main"], main.Branches.Local.Select(b => b.Name));
        Assert.Equal(["origin/main"], main.Branches.Remote.Select(b => b.Name));
        Assert.Equal("Push (1)", main.Sync.PushText);
        Assert.Equal("Topic work", Assert.Single(main.History.Review.Commits, c => c.IsUnpushed).Subject);
        Assert.DoesNotContain(main.Output.Lines, l => l.Text.Contains("Phase 3"));
    }

    [Fact]
    public async Task Paused_rebase_is_shown_with_clear_labels_and_can_be_continued()
    {
        var (_, local, other) = await _temp.CreateWithRemoteAsync();
        await CommitFileAsync(other, "shared.txt", "theirs\n", "Theirs");
        await GitAsync(other, "push");
        await CommitFileAsync(local, "shared.txt", "mine\n", "Mine");
        await GitAsync(local, "config", "pull.rebase", "true");
        using var services = Create();
        var main = services.GetRequiredService<MainViewModel>();
        await main.Repositories.OpenAsync(local);
        await main.Sync.PullCommand.ExecuteAsync(null);

        Assert.Equal("Rebase in progress", main.Changes.OperationText);
        Assert.False(main.Changes.ContinueCommand.CanExecute(null));
        Assert.False(main.Sync.PushCommand.CanExecute(null));
        Assert.Contains("my commit", main.Changes.Conflicted[0].TheirsText);
        await main.Changes.Conflicted[0].UseTheirsCommand.ExecuteAsync(null);
        await main.Changes.ContinueCommand.ExecuteAsync(null);
        Assert.False(main.Changes.IsPaused);
        Assert.Equal("mine\n", File.ReadAllText(Path.Combine(local, "shared.txt")));
        Assert.Equal("Push (1)", main.Sync.PushText);
    }

    [Fact]
    public async Task Refresh_without_changes_keeps_the_users_place()
    {
        var (_, local, _) = await _temp.CreateWithRemoteAsync();
        await CommitFileAsync(local, "a.txt", "a\n", "Mine");
        Write(local, "a.txt", "b\n");
        using var services = Create();
        var main = services.GetRequiredService<MainViewModel>();
        await main.Repositories.OpenAsync(local);
        await WaitUntil(() => main.Changes.Diff.Content.Added == 1 && main.History.Review.Diff.Content.Added == 1);
        object[] before = [main.Changes.Rows, main.Changes.Diff.Content, main.History.Review.Commits, main.History.Review.Diff.Content, main.Explorer.Nodes];
        var lines = main.Output.Lines.Count;

        await main.ActivatedCommand.ExecuteAsync(null);
        await Task.Delay(500);
        object[] after = [main.Changes.Rows, main.Changes.Diff.Content, main.History.Review.Commits, main.History.Review.Diff.Content, main.Explorer.Nodes];
        for (var i = 0; i < before.Length; i++) Assert.Same(before[i], after[i]);
        Assert.Equal(lines, main.Output.Lines.Count);

        // The same file with new content is still noticed.
        Write(local, "a.txt", "b\nc\n");
        await main.ActivatedCommand.ExecuteAsync(null);
        await WaitUntil(() => main.Changes.Diff.Content.Added == 2);
    }

    [Fact]
    public async Task Commit_message_amend_and_fetch_time_stay_with_their_repository()
    {
        var (_, local, other) = await _temp.CreateWithRemoteAsync();
        using var services = Create();
        var main = services.GetRequiredService<MainViewModel>();
        await main.Repositories.OpenAsync(local);
        main.Changes.CommitMessage = "Draft for local";
        await main.Sync.FetchCommand.ExecuteAsync(null);
        Assert.StartsWith("Last fetched", main.Sync.LastFetched);

        await main.Repositories.OpenAsync(other);
        Assert.Equal(("", false), (main.Changes.CommitMessage, main.Changes.Amend));
        Assert.StartsWith("Not fetched", main.Sync.LastFetched);
        main.Changes.Amend = true;
        await WaitUntil(() => main.Changes.CommitMessage == "First");

        await main.Repositories.OpenAsync(local);
        Assert.Equal(("Draft for local", false), (main.Changes.CommitMessage, main.Changes.Amend));
    }

    [Fact]
    public async Task Very_large_comparison_is_not_shown()
    {
        var repo = await _temp.CreateAsync("large");
        Write(repo, "large.txt", string.Concat(Enumerable.Repeat("0123456789\n", 600_000)));
        using var services = Create();
        var main = services.GetRequiredService<MainViewModel>();
        await main.Repositories.OpenAsync(repo);
        await WaitUntil(() => main.Changes.Diff.Content.Unified is [{ Text: "This comparison is too large to show." }]);
    }

    [Theory]
    [InlineData("""{ "IsDark": true }""", Theme.Dark)]
    [InlineData("""{ "IsDark": false }""", Theme.Default)]
    [InlineData("""{ "Theme": "Blue", "IsDark": false }""", Theme.Blue)]
    [InlineData("""{ "Theme": "FromANewerVersion" }""", Theme.Default)]
    [InlineData("""{ "Theme": "7" }""", Theme.Default)]
    public void Theme_is_read_from_older_and_newer_settings(string saved, Theme expected)
    {
        var file = Path.Combine(_temp.Root, "settings.json");
        File.WriteAllText(file, saved);
        using var services = Create(file);
        var settings = services.GetRequiredService<MainViewModel>().Settings;
        Assert.Equal((expected, expected), (settings.Theme, _desktop.Theme));

        // An older version of the app reads only IsDark.
        settings.Themes.Single(t => t.Title == "Dark").ChooseCommand.Execute(null);
        Assert.Contains("\"IsDark\": true", File.ReadAllText(file));
        settings.Themes.Single(t => t.Title == "Default").ChooseCommand.Execute(null);
        Assert.Contains("\"IsDark\": false", File.ReadAllText(file));
    }

    [Fact]
    public async Task Image_is_shown_as_two_pictures_and_other_files_as_code()
    {
        var repo = await _temp.CreateAsync("images");
        Write(repo, "a.PNG", "not really an image");
        Write(repo, "b.txt", "text\n");
        using var services = Create();
        var main = services.GetRequiredService<MainViewModel>();
        await main.Repositories.OpenAsync(repo);
        var diff = main.Changes.Diff;
        main.Changes.SelectedRow = main.Changes.Unstaged[0];
        await WaitUntil(() => diff.IsImage);
        Assert.Equal(new DiffImage("Before · Index", null), diff.BeforeImage);
        Assert.Equal(("After · Working tree", 19), (diff.AfterImage!.Title, diff.AfterImage.Data!.Length));
        Assert.Empty(diff.Content.Unified);

        // Coming back to the window keeps the same picture, and shows a new one.
        var shown = diff.AfterImage;
        await main.ActivatedCommand.ExecuteAsync(null);
        await WaitUntil(() => !diff.IsLoading);
        Assert.Same(shown, diff.AfterImage);
        Write(repo, "a.PNG", "changed");
        await main.ActivatedCommand.ExecuteAsync(null);
        await WaitUntil(() => diff.AfterImage?.Data?.Length == 7);

        main.Changes.SelectedRow = main.Changes.Unstaged[1];
        await WaitUntil(() => diff.Content.Added == 1);
        Assert.Equal((false, null, null), (diff.IsImage, diff.BeforeImage, diff.AfterImage));
    }

    [Fact]
    public async Task Unusual_repositories_open_with_clear_text()
    {
        var empty = await _temp.CreateAsync("empty");
        using var services = Create();
        var main = services.GetRequiredService<MainViewModel>();
        await main.Repositories.OpenAsync(empty);
        Assert.Contains("no commits yet", main.Sync.StatusText);
        Assert.False(main.Sync.PushCommand.CanExecute(null));

        await CommitFileAsync(empty, "a.txt", "a", "First");
        await main.RefreshCommand.ExecuteAsync(null);
        await main.Sync.PushCommand.ExecuteAsync(null);
        Assert.Equal("This repository has no remote to publish to.", main.Session.Notification);
        Assert.False(Assert.Single(main.History.Review.Commits).IsUnpushed);
        await main.Sync.FetchCommand.ExecuteAsync(null);
        Assert.Equal("This repository has no remote to fetch from.", main.Session.Notification);
        Assert.Equal(OutputKind.Warning, main.Output.Lines[^2].Kind);
        Assert.StartsWith("Not fetched", main.Sync.LastFetched);

        // Pulling is not even tried, so Git's long explanation does not appear.
        main.Output.ClearCommand.Execute(null);
        await main.Sync.PullCommand.ExecuteAsync(null);
        Assert.StartsWith("This branch is not published yet, so there is nothing to pull.", main.Session.Notification);
        Assert.Equal([OutputKind.Warning, OutputKind.Normal], main.Output.Lines.Select(l => l.Kind));

        await GitAsync(empty, "switch", "--detach");
        await main.RefreshCommand.ExecuteAsync(null);
        Assert.StartsWith("No branch is checked out", main.Sync.StatusText);
        Assert.Equal("Detached HEAD", main.Session.BranchName);
        Assert.False(main.Sync.PushCommand.CanExecute(null));
    }

    [Fact]
    public async Task Settings_layout_and_last_repository_return_after_a_restart()
    {
        var file = Path.Combine(_temp.Root, "settings.json");
        var repo = await _temp.CreateAsync("remembered");
        using (var first = Create(file))
        {
            var main = first.GetRequiredService<MainViewModel>();
            await main.Repositories.OpenAsync(repo);
            main.Settings.Themes.Single(t => t.Title == "Blue").IsChosen = true;
            main.Settings.ChooseEditorCommand.Execute(null);
            (main.ExplorerWidth, main.Output.Height) = (300, 50);
            main.SaveLayout();
        }

        using var second = Create(file);
        var restarted = second.GetRequiredService<MainViewModel>();
        await restarted.StartAsync();
        Assert.Equal(repo, restarted.Session.Repository);
        Assert.Equal((Theme.Blue, 300, 50), (_desktop.Theme, restarted.ExplorerWidth, restarted.Output.Height));
        Assert.Equal("Blue", Assert.Single(restarted.Settings.Themes, t => t.IsChosen).Title);
        restarted.Session.CreatePath("x.txt").OpenInEditorCommand.Execute(null);
        Assert.Equal(@"C:\Tools\editor.exe", _desktop.OpenedIn);

        // A repository that has since been moved must not stop the app from starting.
        Directory.Move(repo, repo + "-moved");
        using var third = Create(file);
        var moved = third.GetRequiredService<MainViewModel>();
        await moved.StartAsync();
        Assert.Same(moved.Repositories, moved.ActiveDocument);
    }

    [Fact]
    public async Task The_app_can_start_with_a_folder()
    {
        var last = await _temp.CreateAsync("last");
        var chosen = await _temp.CreateAsync("chosen one");
        Write(chosen, "src/a.txt", "a");
        var plain = Directory.CreateDirectory(Path.Combine(_temp.Root, "plain")).FullName;
        using (var first = Create()) await first.GetRequiredService<MainViewModel>().StartAsync(last);

        using var second = Create();
        var main = second.GetRequiredService<MainViewModel>();
        await main.StartAsync(Path.Combine(chosen, "src"));
        Assert.Equal(chosen, main.Session.Repository);
        Assert.Equal(2, main.Repositories.GetAll().Count);

        foreach (var (folder, message) in new[] { (plain, "This folder is not a Git repository."), (plain + "-missing", "The folder was not found") })
        {
            using var services = Create();
            var other = services.GetRequiredService<MainViewModel>();
            await other.StartAsync(folder);
            Assert.Null(other.Session.Repository);
            Assert.Same(other.Repositories, other.ActiveDocument);
            Assert.StartsWith(message, other.Session.Notification);
        }
    }

    private ServiceProvider Create(string? settingsFile = null) =>
        TestServices.Create(dummy: false, desktop: _desktop, settingsFile: settingsFile ?? Path.Combine(_temp.Root, "settings.json"));

    private static async Task WaitUntil(Func<bool> condition)
    {
        for (var i = 0; i < 100 && !condition(); i++) await Task.Delay(50);
        Assert.True(condition());
    }
}
