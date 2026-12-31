using CommunityToolkit.Mvvm.Input;
using VersionSidekick.Presentation.Diffs;
using VersionSidekick.Presentation.Dialogs;
using Microsoft.Extensions.DependencyInjection;
using VersionSidekick.Infrastructure.Dummy.SampleData;
using VersionSidekick.Presentation.Changes;
using VersionSidekick.Presentation.Common;
using VersionSidekick.Presentation.Explorer;
using VersionSidekick.Presentation.Output;
using VersionSidekick.Presentation.Shell;

namespace VersionSidekick.Tests.Presentation;

/// <summary>Every version 1 workflow, on the sample repositories.</summary>
public class SampleWorkflowTests
{
    private readonly FakeDesktop _desktop = new();

    [Fact]
    public async Task Starts_with_the_most_recent_repository()
    {
        var main = await OpenAsync(null);
        Assert.Equal("shop-api", main.Session.RepositoryName);
        Assert.Equal(["Incoming / outgoing", "History", "Working tree"], main.Documents.Select(d => d.Title));
        Assert.Equal(("Incoming (3)", "Outgoing (1)"), (main.Sync.IncomingText, main.Sync.OutgoingText));
        Assert.Equal("main is 3 behind and 1 ahead of origin/main.", main.Sync.StatusText);
    }

    [Fact]
    public async Task Incoming_and_outgoing_commits_can_be_reviewed_before_pull_and_push()
    {
        var main = await OpenAsync();
        var review = main.Sync.Review;
        Assert.Equal("Add validation for required fields", review.SelectedCommit!.Subject);
        await WaitUntil(() => review.Files.Count == 3 && review.Diff.Content.Added == 3);
        review.SelectedFile = review.Files[1];
        await WaitUntil(() => review.Diff.Name == "OrderValidator.cs" && review.Diff.Content.Added == 5);

        main.Sync.IsOutgoing = true;
        Assert.Equal("Fix order title display", Assert.Single(review.Commits).Subject);

        await main.Sync.FetchCommand.ExecuteAsync(null);
        Assert.Equal("Pull (4)", main.Sync.PullText);
        Assert.StartsWith("Last fetched", main.Sync.LastFetched);
        await main.Sync.PullCommand.ExecuteAsync(null);
        Assert.Equal("Pull", main.Sync.PullText);
        await main.Sync.PushCommand.ExecuteAsync(null);
        Assert.Equal("Push", main.Sync.PushText);
        Assert.Contains("up to date", main.Sync.StatusText);
    }

    [Fact]
    public async Task Declining_a_confirmation_changes_nothing()
    {
        var main = await OpenAsync();
        _desktop.Accept = false;
        await main.Sync.PullCommand.ExecuteAsync(null);
        await main.Sync.PushCommand.ExecuteAsync(null);
        await main.Changes.Unstaged[0].DiscardCommand.ExecuteAsync(null);
        await main.Branches.Local.First(b => b.Name == "dev").DeleteCommand.ExecuteAsync(null);
        await main.Branches.Local.First(b => b.Name == "dev").MergeCommand.ExecuteAsync(null);
        await main.Stashes.Stashes[0].DropCommand.ExecuteAsync(null);

        Assert.Equal(["Pull", "Push", "Discard changes", "Delete branch", "Merge branch", "Drop stash"], _desktop.Asked);
        Assert.Equal((3, 5, 1), (main.Changes.Unstaged.Count, main.Branches.Local.Count, main.Stashes.Stashes.Count));
        Assert.Equal("Pull (3)", main.Sync.PullText);
    }

    [Fact]
    public async Task Files_can_be_staged_unstaged_and_discarded()
    {
        var main = await OpenAsync();
        await main.Changes.Unstaged[0].StageCommand.ExecuteAsync(null);
        Assert.Equal(2, main.Changes.Staged.Count);
        await main.Changes.UnstageAllCommand.ExecuteAsync(null);
        Assert.Empty(main.Changes.Staged);
        await main.Changes.Unstaged[0].DiscardCommand.ExecuteAsync(null);
        Assert.Equal(3, main.Changes.Count);

        var group = main.Changes.Rows.OfType<ChangeGroupViewModel>().Last();
        group.ToggleCommand.Execute(null);
        Assert.DoesNotContain(main.Changes.Rows.OfType<WorkingFileViewModel>(), f => !f.IsStaged);
    }

    [Fact]
    public async Task Amend_starts_from_the_last_message()
    {
        var main = await OpenAsync();
        main.Changes.Amend = true;
        await WaitUntil(() => main.Changes.CommitMessage.StartsWith("Fix order title display"));
        main.Changes.CommitMessage = "Reworded";
        await main.Changes.CommitCommand.ExecuteAsync(null);
        Assert.Equal("Reworded", main.History.Review.Commits[0].Subject);
        Assert.Equal("Push (1)", main.Sync.PushText);
    }

    [Fact]
    public async Task Copied_text_is_only_the_code()
    {
        var main = await OpenAsync();
        var diff = main.Sync.Review.Diff;
        for (var i = 0; i < 100 && diff.Content.Added == 0; i++) await Task.Delay(50);
        diff.CopyCommand.Execute(CodeSelection.All(diff.Content.Unified));
        var code = diff.Content.Unified.Where(l => l.Kind != DiffLineKind.Heading).Select(l => l.Source).ToList();
        Assert.Equal(string.Join(Environment.NewLine, code), _desktop.Copied);
        Assert.Equal("Copied", main.Session.Notification);

        // Headings and padding alone leave the clipboard as it is.
        diff.CopyCommand.Execute(CodeSelection.Lines(diff.Content.Unified, 0, 0));
        Assert.StartsWith(code[0], _desktop.Copied);
    }

    [Fact]
    public async Task The_explorer_menu_follows_its_setting()
    {
        var settings = (await OpenAsync()).Settings;
        Assert.True(settings.IsNotInExplorerMenu);
        settings.IsInExplorerMenu = true;
        Assert.True(_desktop.IsOn);
        _desktop.CanChangeMenu = false;
        settings.IsNotInExplorerMenu = true;
        Assert.True(settings.IsInExplorerMenu);
    }

    [Fact]
    public async Task Branches_can_be_searched_switched_created_published_and_deleted()
    {
        var main = await OpenAsync();
        main.Branches.Search = "GIT-UI";
        Assert.Empty(main.Branches.Local);
        await Assert.Single(main.Branches.Remote).SwitchCommand.ExecuteAsync(null);
        Assert.Equal("feature/git-ui", main.Session.BranchName);

        _desktop.Input = "topic";
        await main.Branches.CreateCommand.ExecuteAsync(null);
        Assert.Equal(("topic", "Publish"), (main.Session.BranchName, main.Sync.PushText));
        main.Branches.Search = "";
        await Assert.Single(main.Branches.Local, b => b.Name == "main").SwitchCommand.ExecuteAsync(null);
        _desktop.Input = "second";
        await main.Branches.CreateCommand.ExecuteAsync(null);
        Assert.Equal(("second", "Publish (1)", "Outgoing (1)"), (main.Session.BranchName, main.Sync.PushText, main.Sync.OutgoingText));
        await main.Sync.PushCommand.ExecuteAsync(null);
        Assert.Equal("Push", main.Sync.PushText);

        // This branch is not merged, so a second confirmation is needed.
        _desktop.Asked.Clear();
        await main.Branches.Local.First(b => b.Name.Contains("qa-environment")).DeleteCommand.ExecuteAsync(null);
        Assert.Equal(["Delete branch", "Branch not merged"], _desktop.Asked);
        Assert.DoesNotContain(main.Branches.Local, b => b.Name.Contains("qa-environment"));
    }

    [Fact]
    public async Task Switch_that_would_lose_changes_is_refused()
    {
        var main = await OpenAsync();
        await main.Branches.Local.First(b => b.Name == "fix/order-validation").SwitchCommand.ExecuteAsync(null);
        Assert.StartsWith("This would overwrite", main.Session.Notification);
        Assert.Equal("main", main.Session.BranchName);
    }

    [Fact]
    public async Task Stashes_can_be_saved_viewed_and_popped()
    {
        var main = await OpenAsync();
        await WaitUntil(() => main.Stashes.Diff.Content.Added > 0);
        _desktop.Input = "later";
        await main.Stashes.SaveCommand.ExecuteAsync(null);
        Assert.Equal((0, 2), (main.Changes.Count, main.Stashes.Stashes.Count));
        await main.Stashes.Stashes[0].PopCommand.ExecuteAsync(null);
        Assert.Equal((4, 1), (main.Changes.Count, main.Stashes.Stashes.Count));
    }

    [Fact]
    public async Task Conflicts_can_be_resolved_and_committed_or_aborted()
    {
        var main = await OpenAsync("merge-conflict");
        Assert.True(main.Changes.IsPaused);
        main.Changes.CommitMessage = "Merge";
        Assert.False(main.Changes.CommitCommand.CanExecute(null));
        while (main.Changes.Conflicted.Count > 0) await main.Changes.Conflicted[0].UseOursCommand.ExecuteAsync(null);
        await main.Changes.CommitCommand.ExecuteAsync(null);
        Assert.False(main.Changes.IsPaused);

        var other = await OpenAsync("merge-conflict");
        await other.Changes.AbortCommand.ExecuteAsync(null);
        Assert.False(other.Changes.IsPaused);
    }

    [Fact]
    public async Task History_loads_more_as_it_scrolls()
    {
        var main = await OpenAsync("large-history");
        Assert.Equal("100+ commits", main.History.CountText);
        main.History.Review.LoadMoreCommand!.Execute(null);
        await WaitUntil(() => main.History.Review.Commits.Count == 200);
    }

    [Fact]
    public async Task Unpushed_commits_are_marked_in_History()
    {
        var main = await OpenAsync("shop-api");
        var (commits, selected) = (main.History.Review.Commits, main.History.Review.SelectedCommit);
        Assert.True(main.History.Review.HasUnpushed);
        Assert.Equal(main.Sync.Outgoing.Select(c => c.Hash), commits.Where(c => c.IsUnpushed).Select(c => c.Hash));
        Assert.Contains("Not pushed yet", commits.First(c => c.IsUnpushed).Details);

        main.History.Review.SetUnpushed([]);
        Assert.False(main.History.Review.HasUnpushed);
        Assert.DoesNotContain(commits, c => c.IsUnpushed || c.Details.Contains("Not pushed yet"));
        Assert.Same(commits, main.History.Review.Commits);
        Assert.Same(selected, main.History.Review.SelectedCommit);
    }

    [Fact]
    public async Task Unpushed_commits_are_marked_when_loaded_by_scrolling()
    {
        var main = await OpenAsync("large-history");
        main.History.Review.LoadMoreCommand!.Execute(null);
        await WaitUntil(() => main.History.Review.Commits.Count == 200);
        var late = main.History.Review.Commits[150].Hash;

        var path = main.Session.Repository!;
        await main.Repositories.OpenAsync(SampleRepositories.DefaultPath);
        await main.Repositories.OpenAsync(path);
        Assert.Equal(100, main.History.Review.Commits.Count);
        main.History.Review.SetUnpushed([new Commit(late, "", [], "", "", default, "", "")]);
        Assert.DoesNotContain(main.History.Review.Commits, c => c.IsUnpushed);
        main.History.Review.LoadMoreCommand!.Execute(null);
        await WaitUntil(() => main.History.Review.Commits.Count == 200);
        Assert.Equal(late, Assert.Single(main.History.Review.Commits, c => c.IsUnpushed).Hash);
    }

    [Fact]
    public async Task Empty_failing_and_missing_repositories_are_handled()
    {
        var empty = await OpenAsync("brand-new");
        Assert.True(empty.Sync.Review.IsEmpty && empty.History.Review.IsEmpty && empty.Stashes.IsEmpty);

        var failing = await OpenAsync("failing-remote");
        await failing.Sync.FetchCommand.ExecuteAsync(null);
        Assert.StartsWith("Sign-in to the remote failed", failing.Session.Notification);

        // Each operation is a group with an empty line after it.
        var lines = failing.Output.Lines.ToList();
        var end = lines.FindIndex(l => l.Text.Length == 0);
        Assert.EndsWith("Repository opened", lines[end - 1].Text);
        Assert.Equal(("", OutputKind.Normal), (lines[^1].Text, lines[^1].Kind));
        Assert.EndsWith("git fetch", lines[end + 1].Text);
        Assert.Equal(OutputKind.Normal, lines[end + 1].Kind);
        Assert.All(lines.Skip(end + 2).SkipLast(1), l => Assert.Equal(OutputKind.Error, l.Kind));

        await failing.Repositories.OpenAsync(SampleRepositories.MissingPath);
        Assert.Equal("failing-remote", failing.Session.RepositoryName);
        failing.Repositories.GetAll().Single(r => r.FullPath == SampleRepositories.MissingPath).RemoveCommand.Execute(null);
        Assert.DoesNotContain(failing.Repositories.Recent, r => r.FullPath == SampleRepositories.MissingPath);
    }

    [Fact]
    public async Task Repositories_can_be_opened_cloned_and_created()
    {
        var main = await OpenAsync();
        await main.Repositories.BrowseCommand.ExecuteAsync(null); // Cancelled.
        Assert.Equal("shop-api", main.Session.RepositoryName);

        _desktop.Folder = SampleRepositories.Folder + "clean";
        await main.Repositories.BrowseCommand.ExecuteAsync(null);
        Assert.Equal("clean", main.Session.RepositoryName);

        _desktop.Folder = @"C:\Work";
        _desktop.Input = "https://example.com/team/tools.git";
        await main.Repositories.CloneCommand.ExecuteAsync(null);
        Assert.Equal(@"C:\Work\tools", main.Session.Repository);

        _desktop.Folder = @"C:\Work\fresh";
        await main.Repositories.CreateCommand.ExecuteAsync(null);
        Assert.Equal("fresh", main.Repositories.Recent[0].Name);
    }

    [Fact]
    public async Task Explorer_lists_pages_branches_and_repositories()
    {
        var main = await OpenAsync();
        var root = Root();
        Assert.Equal(["Incoming / outgoing", "History", "Branches", "Stashes (1)"], root.Children.Select(n => n.Title));
        Assert.Equal(["Local (5)", "Remote (5)"], root.Children[2].Children.Select(n => n.Title));

        root.Children[1].IsSelected = true;
        main.Explorer.ActivateSelectedCommand.Execute(null);
        Assert.Same(main.History, main.ActiveDocument);
        Assert.True(root.Children[1].IsActive);

        root.Children[2].IsExpanded = false;
        await main.RefreshCommand.ExecuteAsync(null);
        Assert.False(Root().Children[2].IsExpanded);
        main.Explorer.Search = "dev";
        Assert.True(main.Explorer.Nodes[0].Children[0].IsExpanded);
        Assert.Equal(["dev", "origin/dev"], Leaves(main.Explorer.Nodes).Select(n => n.Title));

        TreeNodeViewModel Root() => main.Explorer.Nodes[0].Children.Single(n => n.IsBold);
    }

    [Fact]
    public async Task Explorer_shows_folders_with_their_repositories()
    {
        var main = await OpenAsync();
        Assert.Equal(["Contoso: shop-api clean failing-remote", "Fabrikam: merge-conflict large-history moved-away", "brand-new", "notes"], Rows());

        _desktop.Input = "Personal";
        main.Explorer.NewFolderCommand.Execute(null);
        Node("Contoso").Folder!.NewCommand.Execute(null); // There is one already.
        Assert.Equal("There is already a folder named Personal.", main.Session.Notification);
        Assert.Equal(["Contoso", "Fabrikam", "Personal", "brand-new", "notes"], main.Explorer.Nodes.Select(n => n.Title));

        // Dragged into a folder, to a place in it, and out again.
        Node("Fabrikam").IsExpanded = false;
        main.Explorer.MoveCommand.Execute(new NodeMove(Node("notes"), Node("Personal"), null));
        main.Explorer.MoveCommand.Execute(new NodeMove(Node("shop-api"), Node("Personal"), Node("notes")));
        main.Explorer.MoveCommand.Execute(new NodeMove(Node("moved-away"), null, Node("brand-new")));
        Assert.Equal(["Contoso: clean failing-remote", "Fabrikam: merge-conflict large-history", "Personal: shop-api notes", "moved-away", "brand-new"], Rows());
        Assert.Equal(4, Node("shop-api").Children.Count);
        Assert.False(Node("Fabrikam").IsExpanded);

        Node("Personal").IsSelected = true;
        main.Explorer.MoveCommand.Execute(new NodeMove(Node("Personal"), null, Node("Contoso")));
        Node("Fabrikam").Folder!.MoveUpCommand.Execute(null);
        Assert.Equal(["Personal", "Fabrikam", "Contoso"], main.Explorer.Nodes.Take(3).Select(n => n.Title));
        Assert.True(Node("Personal").IsSelected);
        Assert.False(Node("Contoso").Folder!.MoveDownCommand.CanExecute(null));

        _desktop.Input = "Mine";
        Node("Personal").Folder!.RenameCommand.Execute(null);
        Node("Fabrikam").Folder!.RemoveCommand.Execute(null);
        Assert.Contains("Nothing on disk is deleted", _desktop.Message);
        Assert.Equal(["Mine: shop-api notes", "Contoso: clean failing-remote", "moved-away", "brand-new", "merge-conflict", "large-history"], Rows().Order(Comparer<string>.Create((_, _) => 0)));

        // Removed from the list, the open repository leaves its folder.
        await Node("shop-api").Repository!.RemoveCommand.ExecuteAsync(null);
        Assert.Contains("Mine: notes", Rows());
        Assert.DoesNotContain(main.Explorer.Nodes, n => n.Title == "shop-api");

        IEnumerable<string> Rows() => main.Explorer.Nodes.Select(n => n.Folder is null ? n.Title : $"{n.Title}: {string.Join(' ', n.Children.Select(c => c.Title))}");
        TreeNodeViewModel Node(string name) => main.Explorer.Nodes.SelectMany(n => n.Folder is null ? [n] : n.Children.Prepend(n)).Single(n => n.Title == name);
    }

    [Fact]
    public async Task Explorer_shows_all_repositories_in_the_users_order()
    {
        var main = await OpenAsync();
        foreach (var folder in new[] { "Contoso", "Fabrikam" }) main.Repositories.List.RemoveFolder(folder);
        string[] names = ["shop-api", "clean", "brand-new", "merge-conflict", "large-history", "failing-remote", "notes", "moved-away"];
        Assert.Equal(names, Titles());
        Assert.Equal("shop-api", Open().Title);

        // Opening does not move a repository, and only the open one has anything below it.
        await OpenNodeAsync("notes");
        Assert.Equal(names, Titles());
        Assert.Equal("notes", Open().Title);
        Assert.Equal(["notes"], main.Explorer.Nodes.Where(n => n.Children.Count > 0).Select(n => n.Title));

        // Dragged, and moved from the menu. The selection stays on the repository.
        Node("notes").IsSelected = true;
        main.Explorer.MoveCommand.Execute(new NodeMove(Node("notes"), null, Node("clean")));
        Assert.Equal(["shop-api", "notes", "clean"], Titles().Take(3));
        Assert.True(Node("notes").IsSelected);
        Assert.Equal(4, Open().Children.Count);
        Node("notes").Repository!.MoveUpCommand.Execute(null);
        Assert.Equal(["notes", "shop-api"], Titles().Take(2));
        Assert.False(Node("notes").Repository!.MoveUpCommand.CanExecute(null));
        Assert.True(Node("notes").Repository!.MoveDownCommand.CanExecute(null));
        main.Explorer.MoveCommand.Execute(new NodeMove(Node("notes"), null, null));
        Assert.Equal("notes", Titles()[^1]);
        Assert.False(Node("notes").Repository!.MoveDownCommand.CanExecute(null));

        // New ones come last.
        _desktop.Folder = SampleRepositories.Folder + "shop-web";
        await main.Repositories.BrowseCommand.ExecuteAsync(null);
        Assert.Equal(["notes", "shop-web"], Titles().TakeLast(2));

        // Removing the open repository opens the most recent other one, but only if the user agrees.
        await OpenNodeAsync("notes");
        await OpenNodeAsync("clean");
        _desktop.Accept = false;
        await Node("clean").Repository!.RemoveCommand.ExecuteAsync(null);
        Assert.Equal(("Remove from list", "clean"), (_desktop.Asked[^1], Open().Title));
        _desktop.Accept = true;
        await Node("clean").Repository!.RemoveCommand.ExecuteAsync(null);
        Assert.Equal(("notes", SampleRepositories.Folder + "notes"), (Open().Title, main.Session.Repository));
        Assert.Equal("Removed clean from the list and opened notes. No files were changed.", main.Session.Notification);
        Assert.DoesNotContain("clean", Titles());

        // Those that cannot be opened are skipped. The last one stays on screen, because there is nothing else to show.
        while (main.Repositories.GetAll().FirstOrDefault(r => !r.IsOpen && r.FullPath != SampleRepositories.MissingPath) is { } other)
            await other.RemoveCommand.ExecuteAsync(null);
        await Node("notes").Repository!.RemoveCommand.ExecuteAsync(null);
        Assert.Equal("Removed notes from the list. It stays on screen until you open another repository.", main.Session.Notification);
        Assert.Equal(["moved-away", "notes"], Titles());
        Assert.Equal("notes", Open().Title);
        Assert.False(Open().Repository!.MoveUpCommand.CanExecute(null) || Open().Repository!.MoveDownCommand.CanExecute(null));

        main.Explorer.Search = "main";
        Assert.Equal(["notes"], Titles());
        Assert.False(main.Explorer.MoveCommand.CanExecute(null));

        List<string> Titles() => [.. main.Explorer.Nodes.Select(n => n.Title)];
        TreeNodeViewModel Node(string name) => main.Explorer.Nodes.Single(n => n.Title == name);
        TreeNodeViewModel Open() => main.Explorer.Nodes.Single(n => n.IsBold);
        Task OpenNodeAsync(string name) => ((IAsyncRelayCommand)Node(name).ActivateCommand!).ExecuteAsync(null);
    }

    [Fact]
    public async Task Documents_open_and_close_and_theme_and_paths_work()
    {
        var main = await OpenAsync();
        main.ShowCommand.Execute(DocumentKind.Settings);
        Assert.Same(main.Settings, main.ActiveDocument);
        main.CloseCommand.Execute(main.Settings);
        Assert.Same(main.Sync, main.ActiveDocument);
        Assert.Equal(3, main.Documents.Count);

        Assert.Equal([("Default", true), ("Blue", false), ("Dark", false)], main.Settings.Themes.Select(t => (t.Title, t.IsChosen)));
        main.Settings.Themes[1].ChooseCommand.Execute(null);
        Assert.Equal(Theme.Blue, _desktop.Theme);
        Assert.Equal([false, true, false], main.Settings.Themes.Select(t => t.IsChosen));

        var location = main.Changes.Staged[0].Location;
        location.OpenInExplorerCommand.Execute(null);
        Assert.StartsWith("Location not found", main.Session.Notification);
        location.CopyCommand.Execute(null);
        Assert.Equal(SampleRepositories.DefaultPath + @"\src\ViewModels\OrderViewModel.cs", _desktop.Copied);
    }

    [Fact]
    public async Task About_shows_the_version_and_the_trademark_notice()
    {
        var main = await OpenAsync();
        main.AboutCommand.Execute(null);
        Assert.Contains("About", _desktop.Asked);
        var about = new AboutViewModel();
        Assert.Matches(@"^Version \d+\.\d+\.\d+$", about.Version);
        Assert.Contains("not affiliated with or endorsed by the Git Project", about.Notice);
    }

    [Fact]
    public async Task Fetch_can_be_cancelled()
    {
        var main = Create(simulateDelays: true);
        await main.StartAsync();
        var fetch = main.Sync.FetchCommand.ExecuteAsync(null);
        Assert.True(main.Sync.CancelCommand.CanExecute(null));
        main.Sync.CancelCommand.Execute(null);
        await fetch;
        Assert.Equal("Cancelled", main.Session.Message);
    }

    private MainViewModel Create(bool simulateDelays = false) =>
        TestServices.Create(dummy: true, simulateDelays, _desktop).GetRequiredService<MainViewModel>();

    private async Task<MainViewModel> OpenAsync(string? name = "shop-api")
    {
        var main = Create();
        if (name is null) await main.StartAsync();
        else await main.Repositories.OpenAsync(SampleRepositories.Folder + name);
        return main;
    }

    private static IEnumerable<TreeNodeViewModel> Leaves(IEnumerable<TreeNodeViewModel> nodes) =>
        nodes.SelectMany(n => n.Children.Count == 0 ? [n] : Leaves(n.Children));

    private static async Task WaitUntil(Func<bool> condition)
    {
        for (var i = 0; i < 100 && !condition(); i++) await Task.Delay(50);
        Assert.True(condition());
    }
}
