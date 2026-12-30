using Microsoft.Extensions.DependencyInjection;
using VersionSidekick.Infrastructure.Dummy.SampleData;
using VersionSidekick.Presentation.Common;
using VersionSidekick.Presentation.Explorer;
using VersionSidekick.Presentation.Output;
using VersionSidekick.Presentation.Repositories;
using VersionSidekick.Presentation.Shell;

namespace VersionSidekick.Tests.Presentation;

/// <summary>The Repositories document and the quick switch, on the sample repositories.</summary>
public class WorkspaceTests
{
    private readonly FakeDesktop _desktop = new();

    [Fact]
    public async Task Repositories_are_shown_in_groups_with_their_status()
    {
        var main = await ShowAsync();
        Assert.Equal(["Contoso (3)", "shop-api", "clean", "failing-remote", "Fabrikam (3)", "large-history", "merge-conflict", "moved-away", "No folder (2)", "brand-new", "notes"], Titles(main));

        var shop = Row(main, "shop-api");
        Assert.Equal(("main", "↓ 3  ↑ 1", "4 changes", true), (shop.Branch, shop.SyncText, shop.ChangesText, shop.IsOpen));
        Assert.Equal(("↓ 0  ↑ 0", "Clean", false), (Row(main, "clean").SyncText, Row(main, "clean").ChangesText, Row(main, "clean").NeedsAttention));
        Assert.Equal(("Not published", "1 change"), (Row(main, "notes").SyncText, Row(main, "notes").ChangesText));
        Assert.Equal("3 changes", Row(main, "merge-conflict").ChangesText);
        Assert.Equal("Folder not found", Row(main, "moved-away").Problem);
        Assert.StartsWith("shop-api, open, pinned, favourite, main, incoming 3  outgoing 1, 4 changes", shop.Summary);

        // The open repository follows every operation.
        await main.Sync.PullCommand.ExecuteAsync(null);
        Assert.StartsWith("↓ 0", shop.SyncText);
    }

    [Fact]
    public async Task The_list_can_be_filtered_and_collapsed()
    {
        var main = await ShowAsync();
        main.Repositories.IsFavouritesOnly = true;
        Assert.Equal(["Contoso (1)", "shop-api", "Fabrikam (1)", "merge-conflict"], Titles(main));
        main.Repositories.IsShowingAll = true;
        Group(main, "Contoso").ToggleCommand.Execute(null);
        Assert.Equal(["Contoso (3)", "Fabrikam (3)"], Titles(main).Take(2));

        main.Repositories.Filter = "CONTOSO";
        Assert.Equal(["Contoso (3)", "shop-api", "clean", "failing-remote"], Titles(main));
        main.Repositories.Filter = "nothing like this";
        Assert.Empty(main.Repositories.Rows);
        Assert.Contains("matches", main.Repositories.EmptyText);
    }

    [Fact]
    public async Task Favourites_pins_and_groups_can_be_changed()
    {
        var main = await ShowAsync();
        var notes = Row(main, "notes");
        notes.TogglePinCommand.Execute(null);
        notes.ToggleFavouriteCommand.Execute(null);
        Assert.Equal(["notes", "brand-new"], Titles(main).TakeLast(2));
        Assert.Same(notes, Row(main, "notes"));
        Assert.Equal((true, "Unpin", "1 change"), (notes.IsFavourite, notes.PinText, notes.ChangesText));

        Assert.Equal(["Contoso", "Fabrikam", "No folder", "New folder…"], notes.GroupChoices.Select(c => c.Title));
        Assert.False(notes.GroupChoices[2].ChooseCommand.CanExecute(null));
        notes.GroupChoices[0].ChooseCommand.Execute(null);
        Assert.Equal("Contoso", notes.Entry.Group);
        _desktop.Input = "Personal";
        notes.GroupChoices[^1].ChooseCommand.Execute(null);
        Assert.Contains("Personal (1)", Titles(main));

        _desktop.Input = "Fabrikam";
        Group(main, "Personal").RenameCommand.Execute(null);
        Assert.Contains("Fabrikam (4)", Titles(main));
        _desktop.Accept = false;
        Group(main, "Fabrikam").RemoveCommand.Execute(null);
        Assert.Contains("Fabrikam (4)", Titles(main));
        _desktop.Accept = true;
        Group(main, "Fabrikam").RemoveCommand.Execute(null);
        Assert.Contains("No folder (5)", Titles(main));
        Assert.False(Group(main, "").RenameCommand.CanExecute(null));
    }

    [Fact]
    public async Task Fetching_all_continues_after_a_failure()
    {
        var main = await ShowAsync();
        await main.Repositories.FetchAllCommand.ExecuteAsync(null);
        Assert.Equal("Fetched 4 of 8. 2 failed, 2 have no remote.", main.Session.Notification);
        Assert.Equal(("Fetched", "↓ 4  ↑ 1"), (Row(main, "shop-api").FetchText, Row(main, "shop-api").SyncText));
        Assert.Equal("Failed", Row(main, "failing-remote").FetchText);
        Assert.StartsWith("Sign-in to the remote failed", Row(main, "failing-remote").FetchError);
        Assert.Equal("Fetched", Row(main, "large-history").FetchText);
        Assert.Equal("No remote", Row(main, "notes").FetchText);
        Assert.StartsWith("Last fetched", main.Sync.LastFetched);

        await Row(main, "failing-remote").FetchCommand.ExecuteAsync(null);
        Assert.StartsWith("failing-remote: Sign-in", main.Session.Notification);
        await Group(main, "No folder").FetchCommand.ExecuteAsync(null);
        Assert.Equal("Fetched 0 of 2. 2 have no remote.", main.Session.Notification);
        await main.Repositories.RefreshShownCommand.ExecuteAsync(null);
        Assert.Equal("", Row(main, "clean").FetchText);
    }

    [Fact]
    public async Task Pulling_a_folder_only_moves_forward_and_names_what_needs_attention()
    {
        var main = await ShowAsync();
        var list = main.Repositories.List;
        list.Move(Row(main, "shop-api").FullPath, "Shop", null);
        list.Add([SampleRepositories.Folder + "shop-web"], "Shop");
        await WaitUntil(() => Row(main, "shop-web").IsLoaded);
        Assert.Equal(("Shop", "↓3"), (Shop().Title, Shop().Track));

        await Shop().Folder!.FetchCommand.ExecuteAsync(null);
        Assert.Equal("Fetched 2 of 2.", main.Session.Notification);
        Assert.Equal("↓5", Shop().Track);

        // The open repository has its own commit, and the other one only has to move forward.
        await Shop().Folder!.PullCommand.ExecuteAsync(null);
        Assert.Equal("Pulled 1 of 2. shop-api needs its own pull.", main.Session.Notification);
        Assert.Equal(OutputKind.Warning, main.Output.Lines.Last(l => l.Text.Length > 0).Kind);
        Assert.Equal(("Pulled", "↓ 0  ↑ 0"), (Row(main, "shop-web").FetchText, Row(main, "shop-web").SyncText));
        Assert.Equal(("Not pulled", "↓ 4  ↑ 1"), (Row(main, "shop-api").FetchText, Row(main, "shop-api").SyncText));
        Assert.StartsWith("You and the remote both have new commits", Row(main, "shop-api").FetchError);
        Assert.Equal("↓4", Shop().Track);

        await main.Repositories.PullAsync([Row(main, "shop-web")]);
        Assert.Equal("Already up to date.", main.Session.Notification);
        await main.Repositories.PullAsync(main.Repositories.GetAll());
        Assert.Equal("Pulled 0 of 9. 4 were already up to date. shop-api needs its own pull. brand-new, notes have nothing to pull from. failing-remote, moved-away failed.",
            main.Session.Notification);

        // Nothing to do in an empty folder.
        list.AddFolder("Empty");
        var empty = main.Explorer.Nodes.Single(n => n.Title == "Empty").Folder!;
        Assert.False(empty.PullCommand.CanExecute(null) || empty.FetchCommand.CanExecute(null));

        TreeNodeViewModel Shop() => main.Explorer.Nodes.Single(n => n.Title == "Shop");
    }

    [Fact]
    public async Task Folders_show_their_incoming_commits_from_the_start()
    {
        var main = Create();
        await main.StartAsync();
        Assert.Equal(["Contoso", "Fabrikam", "brand-new", "notes"], main.Explorer.Nodes.Select(n => n.Title));
        await WaitUntil(() => main.Repositories.GetAll().Where(r => r.Entry.Group is not null).All(r => r.IsLoaded));
        Assert.Equal(["↓3", ""], main.Explorer.Nodes.Take(2).Select(n => n.Track));
        Assert.False(Row(main, "notes").IsLoaded);

        // Moved to a folder, its status is needed too.
        Row(main, "notes").GroupChoices[0].ChooseCommand.Execute(null);
        await WaitUntil(() => Row(main, "notes").IsLoaded);
    }

    [Fact]
    public async Task Cancelling_a_fetch_keeps_what_was_done()
    {
        var main = Create(simulateDelays: true);
        await main.StartAsync();
        main.ShowCommand.Execute(DocumentKind.Repositories);
        var fetch = main.Repositories.FetchAllCommand.ExecuteAsync(null);
        Assert.Equal("Waiting", Row(main, "notes").FetchText);
        Assert.False(Row(main, "clean").OpenCommand.CanExecute(null));
        await WaitUntil(() => Row(main, "shop-api").FetchText == "Fetched" && main.Session.Message.StartsWith("Fetching 2 of 8: clean"));
        main.Sync.CancelCommand.Execute(null);
        await fetch;
        Assert.Equal("Cancelled. Fetched 1 of 8.", main.Session.Notification);
        Assert.Equal(("Fetched", "Skipped", "Skipped"), (Row(main, "shop-api").FetchText, Row(main, "clean").FetchText, Row(main, "notes").FetchText));
        Assert.True(Row(main, "clean").OpenCommand.CanExecute(null));
    }

    [Fact]
    public async Task Cancelling_a_pull_keeps_what_was_done()
    {
        var main = Create(simulateDelays: true);
        await main.StartAsync();
        var pull = main.Explorer.Nodes[0].Folder!.PullCommand.ExecuteAsync(null);
        await WaitUntil(() => Row(main, "shop-api").FetchText == "Not pulled" && main.Session.Message.StartsWith("Pulling 2 of 3: clean"));
        main.Sync.CancelCommand.Execute(null);
        await pull;
        Assert.Equal("Cancelled. Pulled 0 of 3. shop-api needs its own pull.", main.Session.Notification);
        Assert.Equal(("Skipped", "Skipped"), (Row(main, "clean").FetchText, Row(main, "failing-remote").FetchText));
    }

    [Fact]
    public async Task Repositories_in_a_folder_can_be_found_and_added()
    {
        var main = await ShowAsync();
        var finder = main.Repositories.Finder;
        _desktop.Folder = SampleRepositories.Folder;
        await finder.FindCommand.ExecuteAsync(null);
        Assert.Equal(["shop-tools", "shop-web"], finder.Found.Select(f => f.Name));
        Assert.StartsWith("Found 2 repositories in", finder.Title);

        finder.IsAllSelected = false;
        await finder.AddCommand.ExecuteAsync(null);
        Assert.True(finder.IsOpen);
        finder.Found[1].IsSelected = true;
        finder.Group = "contoso";
        await finder.AddCommand.ExecuteAsync(null);
        Assert.False(finder.IsOpen);
        Assert.Equal("Contoso", Row(main, "shop-web").Entry.Group);
        Assert.Equal("Added 1 repository", main.Session.Notification);
        await WaitUntil(() => Row(main, "shop-web").ChangesText == "Clean");

        await finder.FindCommand.ExecuteAsync(null);
        Assert.Equal("shop-tools", Assert.Single(finder.Found).Name);
        await finder.AddCommand.ExecuteAsync(null);
        await finder.FindCommand.ExecuteAsync(null);
        Assert.Equal((false, "No new repositories found"), (finder.IsOpen, main.Session.Notification));
    }

    [Fact]
    public async Task A_moved_repository_can_be_located_or_removed()
    {
        var main = await ShowAsync();
        var missing = Row(main, "moved-away");
        Assert.False(Row(main, "clean").LocateCommand.CanExecute(null));

        _desktop.Folder = SampleRepositories.DefaultPath;
        await missing.LocateCommand.ExecuteAsync(null);
        Assert.StartsWith("shop-api is already in the list", main.Session.Notification);
        Assert.Same(missing, Row(main, "moved-away"));

        _desktop.Folder = SampleRepositories.Folder + "shop-web";
        await missing.LocateCommand.ExecuteAsync(null);
        Assert.Equal(("Fabrikam", "Clean"), (Row(main, "shop-web").Entry.Group, Row(main, "shop-web").ChangesText));
        Assert.DoesNotContain("moved-away", Titles(main));

        Row(main, "shop-web").RemoveCommand.Execute(null);
        Assert.DoesNotContain("shop-web", Titles(main));
        Assert.Contains("files were not changed", main.Session.Notification);
    }

    [Fact]
    public async Task The_quick_switch_works_with_the_keyboard()
    {
        var main = await ShowAsync();
        main.OpenRepositoryPickerCommand.Execute(null);
        var picker = main.Repositories.Picker;
        Assert.Equal([("shop-api", "Pinned"), ("clean", "Recent")], picker.Items.Take(2).Select(i => (i.Repository.Name, i.Kind)));
        Assert.Equal(8, picker.Items.Count);
        Assert.Equal("clean", picker.Selected!.Repository.Name);
        picker.NextCommand.Execute(null);
        picker.NextCommand.Execute(null);
        picker.PreviousCommand.Execute(null);
        Assert.Equal("brand-new", picker.Selected.Repository.Name);

        picker.Search = "merge";
        picker.OpenCommand.Execute(null);
        await WaitUntil(() => main.Session is { RepositoryName: "merge-conflict", IsBusy: false });
        Assert.False(main.IsRepositoryPickerOpen);
        main.OpenRepositoryPickerCommand.Execute(null);
        Assert.Equal("", picker.Search);
        picker.Search = "no such repository";
        picker.NextCommand.Execute(null);
        picker.OpenCommand.Execute(null);
        Assert.Null(picker.Selected);
    }

    [Fact]
    public async Task Each_repository_keeps_its_own_draft_amend_choice_and_fetch_time()
    {
        var main = await ShowAsync();
        await main.Sync.FetchCommand.ExecuteAsync(null);
        main.Changes.Amend = true;
        await WaitUntil(() => main.Changes.CommitMessage.Length > 0);
        main.Changes.CommitMessage = "Shop message";

        await Row(main, "clean").OpenCommand.ExecuteAsync(null);
        Assert.Equal(("", false), (main.Changes.CommitMessage, main.Changes.Amend));
        Assert.StartsWith("Not fetched", main.Sync.LastFetched);
        main.Changes.CommitMessage = "Clean message";

        await Row(main, "shop-api").OpenCommand.ExecuteAsync(null);
        Assert.Equal(("Shop message", true), (main.Changes.CommitMessage, main.Changes.Amend));
        Assert.StartsWith("Last fetched", main.Sync.LastFetched);
        await Row(main, "clean").OpenCommand.ExecuteAsync(null);
        Assert.Equal(("Clean message", false), (main.Changes.CommitMessage, main.Changes.Amend));
    }

    [Fact]
    public async Task A_message_that_loads_after_switching_is_dropped()
    {
        var main = Create(simulateDelays: true);
        await main.StartAsync();
        main.Changes.Amend = true; // Starts loading the last message.
        await main.Repositories.OpenAsync(SampleRepositories.Folder + "clean");
        await Task.Delay(400);
        Assert.Equal(("", false), (main.Changes.CommitMessage, main.Changes.Amend));

        // Coming back loads it again.
        await main.Repositories.OpenAsync(SampleRepositories.DefaultPath);
        Assert.True(main.Changes.Amend);
        await WaitUntil(() => main.Changes.CommitMessage.StartsWith("Fix order title display"));
    }

    [Fact]
    public async Task Folders_open_in_other_programs()
    {
        var main = await ShowAsync();
        Row(main, "shop-api").Location.OpenInCommand.Execute(FolderTool.Terminal);
        Assert.StartsWith("Location not found", main.Session.Notification);

        var folder = new PathViewModel(Path.GetTempPath(), main.Session);
        folder.OpenInCommand.Execute(FolderTool.VisualStudio);
        Assert.Equal((Path.GetTempPath(), FolderTool.VisualStudio), _desktop.OpenedFolder);
        _desktop.Missing = FolderTool.VisualStudioCode;
        folder.OpenInCommand.Execute(FolderTool.VisualStudioCode);
        Assert.StartsWith("VS Code could not be started", main.Session.Notification);
    }

    private static IEnumerable<string> Titles(MainViewModel main) =>
        main.Repositories.Rows.Select(r => r is RepositoryGroupViewModel group ? group.Title : ((RepositoryViewModel)r).Name);

    private static RepositoryViewModel Row(MainViewModel main, string name) => main.Repositories.GetAll().Single(r => r.Name == name);

    private static RepositoryGroupViewModel Group(MainViewModel main, string name) =>
        main.Repositories.Rows.OfType<RepositoryGroupViewModel>().Single(g => g.Name == (name == "No folder" ? "" : name));

    private MainViewModel Create(bool simulateDelays = false) =>
        TestServices.Create(dummy: true, simulateDelays, _desktop).GetRequiredService<MainViewModel>();

    private async Task<MainViewModel> ShowAsync()
    {
        var main = Create();
        await main.StartAsync();
        main.ShowCommand.Execute(DocumentKind.Repositories);
        await WaitUntil(() => Row(main, "moved-away").Problem.Length > 0 && Row(main, "notes").ChangesText.Length > 0);
        return main;
    }

    private static async Task WaitUntil(Func<bool> condition)
    {
        for (var i = 0; i < 100 && !condition(); i++) await Task.Delay(50);
        Assert.True(condition());
    }
}
