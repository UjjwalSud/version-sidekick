using Microsoft.Extensions.DependencyInjection;
using VersionSidekick.Infrastructure.Dummy.SampleData;
using VersionSidekick.Presentation.Changes;
using VersionSidekick.Presentation.Shell;

namespace VersionSidekick.Tests.Presentation;

/// <summary>The folder tree, filter and folder actions of Git Changes.</summary>
public class ChangeTreeTests
{
    private readonly FakeDesktop _desktop = new();

    [Fact]
    public async Task Files_are_shown_in_their_folders()
    {
        var main = await OpenAsync();
        Assert.Equal(
        [
            "Staged changes (1)", @"0 src\ViewModels", "12 OrderViewModel.cs",
            "Changes (3)", "0 docs", "12 README.md", "0 src", "12 Services", "24 OrderService.cs", "12 Views", "24 OrderDetails.xaml",
        ], Rows(main));

        main.Changes.IsList = true;
        Assert.Equal(["Staged changes (1)", @"0 OrderViewModel.cs src\ViewModels", "Changes (3)"], Rows(main).Take(3));
        Assert.False(main.Session.Settings.Current.IsChangesTree);
    }

    [Fact]
    public void Folders_come_first_and_single_folders_are_joined()
    {
        var main = Create();
        string[] paths = ["b.txt", "A.txt", "src/a/b/one.cs", "src/a/b/two.cs", "src/a/c/three.cs", "Docs/x/y/z.md", "inner/"];
        List<string> rows = [];
        ChangeTree.Walk([.. paths.Select(p => new WorkingFileViewModel(new FileChange(p, ChangeKind.Untracked), false, main.Session, main.Changes))],
            (folder, files, depth) =>
            {
                rows.Add($"{depth} {folder.Name} [{folder.Path}] {files.Count}");
                return folder.Name != "c";
            }, (file, depth) => rows.Add($"{depth} {file.Name}"));
        Assert.Equal(
        [
            "0 Docs/x/y [Docs/x/y] 1", "1 z.md", "0 src/a [src/a] 3", "1 b [src/a/b] 2", "2 one.cs", "2 two.cs", "1 c [src/a/c] 1",
            "0 A.txt", "0 b.txt", "0 inner",
        ], rows);
    }

    [Fact]
    public void The_tree_or_list_choice_is_kept_after_a_restart()
    {
        var folder = Directory.CreateTempSubdirectory("version-sidekick-tests-").FullName;
        try
        {
            var file = Path.Combine(folder, "settings.json");
            Assert.True(Start().IsTree);
            Start().IsList = true;
            Assert.True(Start().IsList);

            ChangesViewModel Start() => TestServices.Create(dummy: false, settingsFile: file).GetRequiredService<MainViewModel>().Changes;
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public async Task A_folder_can_be_staged_unstaged_and_discarded()
    {
        var main = await OpenAsync();
        await Folder(main, "src").StageCommand.ExecuteAsync(null);
        Assert.Equal((3, 1), (main.Changes.Staged.Count, main.Changes.Unstaged.Count));
        Assert.False(Folder(main, "src").CanDiscard);
        await Folder(main, "src/Services").StageCommand.ExecuteAsync(null);
        Assert.Equal((2, 2), (main.Changes.Staged.Count, main.Changes.Unstaged.Count));
        await main.Changes.UnstageAllCommand.ExecuteAsync(null);

        _desktop.Accept = false;
        await Folder(main, "src").DiscardCommand.ExecuteAsync(null);
        Assert.Equal(4, main.Changes.Count);
        Assert.Equal(@"Your changes to 3 files in src will be permanently lost.", _desktop.Message);
        _desktop.Accept = true;
        await Folder(main, "src").DiscardCommand.ExecuteAsync(null);
        Assert.Equal("docs/README.md", Assert.Single(main.Changes.Unstaged).Path);
    }

    [Fact]
    public async Task The_confirmation_says_how_many_new_files_are_deleted()
    {
        var main = await OpenAsync("large-history");
        _desktop.Accept = false;
        await Folder(main, "generated").DiscardCommand.ExecuteAsync(null);
        Assert.Equal("Your changes to 1500 files in generated will be permanently lost. All of them are new files and will be deleted.", _desktop.Message);
        Assert.Equal(1501, main.Changes.Count);
    }

    [Fact]
    public async Task The_filter_limits_what_the_buttons_do_but_not_the_commit()
    {
        var main = await OpenAsync();
        Folder(main, "src").ToggleCommand.Execute(null);
        main.Changes.Filter = @"SRC\services";
        Assert.Equal(["Staged changes (0 of 1)", "Changes (1 of 3)", @"0 src\Services", "12 OrderService.cs"], Rows(main));
        Assert.Equal("Stage shown", main.Changes.Rows.OfType<ChangeGroupViewModel>().Last().ActionText);
        await main.Changes.StageAllCommand.ExecuteAsync(null);
        Assert.Equal((2, 2), (main.Changes.Staged.Count, main.Changes.Unstaged.Count));

        main.Changes.Filter = "docs";
        main.Changes.CommitMessage = "Everything staged";
        await main.Changes.CommitCommand.ExecuteAsync(null);
        Assert.Equal((0, 2), (main.Changes.Staged.Count, main.Changes.Unstaged.Count));

        await main.Repositories.OpenAsync(SampleRepositories.Folder + "merge-conflict");
        Assert.Equal("", main.Changes.Filter);
    }

    [Fact]
    public async Task Collapsed_folders_and_the_selected_row_survive_a_refresh()
    {
        var main = await OpenAsync();
        main.Changes.SelectedRow = main.Changes.Unstaged.Single(f => f.Name == "OrderDetails.xaml");
        Folder(main, "src").ToggleCommand.Execute(null);
        Assert.Null(main.Changes.SelectedRow);
        Assert.Equal("OrderDetails.xaml", main.Changes.Diff.Name); // Its comparison stays open.

        main.Changes.SelectedRow = Folder(main, "src");
        await Folder(main, "docs").StageCommand.ExecuteAsync(null);
        Assert.Same(Folder(main, "src"), main.Changes.SelectedRow);
        Assert.False(Folder(main, "src").IsExpanded);

        main.Changes.CollapseSelectedCommand.Execute(null);
        Assert.False(Folder(main, "src").IsExpanded);
        main.Changes.ExpandSelectedCommand.Execute(null);
        Assert.True(Folder(main, "src").IsExpanded);
        main.Changes.ActivateSelectedCommand.Execute(null);
        Assert.False(Folder(main, "src").IsExpanded);
    }

    [Fact]
    public async Task Conflicts_have_no_folder_actions()
    {
        var main = await OpenAsync("merge-conflict");
        var folder = Folder(main, "src/Models", last: false);
        Assert.Equal((false, false), (folder.CanStage, folder.CanDiscard));
    }

    private static IEnumerable<string> Rows(MainViewModel main) => main.Changes.Rows.Select(r => r switch
    {
        ChangeGroupViewModel group => group.Title,
        ChangeFolderViewModel folder => $"{folder.Indent} {folder.Name}",
        WorkingFileViewModel file => $"{file.Indent} {file.Name} {file.FolderText}".Trim(),
        _ => "",
    });

    /// <summary>The folder in the last section that has it, or in the first.</summary>
    private static ChangeFolderViewModel Folder(MainViewModel main, string path, bool last = true)
    {
        var folders = main.Changes.Rows.OfType<ChangeFolderViewModel>().Where(f => f.Path == path);
        return last ? folders.Last() : folders.First();
    }

    private MainViewModel Create() => TestServices.Create(dummy: true, desktop: _desktop).GetRequiredService<MainViewModel>();

    private async Task<MainViewModel> OpenAsync(string name = "shop-api")
    {
        var main = Create();
        await main.Repositories.OpenAsync(SampleRepositories.Folder + name);
        return main;
    }
}
