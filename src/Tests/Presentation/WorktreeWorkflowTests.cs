using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using VersionSidekick.Infrastructure.Dummy.SampleData;
using VersionSidekick.Presentation.Branches;
using VersionSidekick.Presentation.Explorer;
using VersionSidekick.Presentation.Output;
using VersionSidekick.Presentation.Shell;
using static VersionSidekick.Tests.Common.TempRepositories;

namespace VersionSidekick.Tests.Presentation;

/// <summary>Creating branches, and working on two at once in separate folders.</summary>
public sealed class WorktreeWorkflowTests : IDisposable
{
    private readonly TempRepositories _temp = new();
    private readonly FakeDesktop _desktop = new();

    public void Dispose() => _temp.Dispose();

    [Fact]
    public async Task The_folder_follows_the_name_until_the_user_changes_it()
    {
        var main = await OpenSampleAsync();
        var window = await ShowAsync(main, w =>
        {
            Assert.Equal(("Create branch", "Create", true, true), (w.Title, w.Action, w.IsNew, w.IsCheckout));
            Assert.Equal(("main", "main"), (w.Bases[0].Name, w.Base!.Name));
            Assert.Equal(10, w.Bases.Count);
        });
        Assert.Equal((false, "Enter a name for the branch."), (window.CanAccept, window.Problem));
        window.Name = "feature/log:in ";
        Assert.True(window.CanAccept);

        window.IsSeparate = true;
        Assert.Equal((true, false), (window.IsCheckout, window.CanChooseCheckout));
        Assert.Equal(@"C:\Samples\shop-api-feature-log-in", window.Folder);
        await WaitUntil(() => window.CanAccept);
        window.Name = "";
        Assert.Equal(("", false), (window.Folder, window.CanAccept));
        window.Name = "other";
        Assert.Equal(@"C:\Samples\shop-api-other", window.Folder);

        _desktop.Folder = @"C:\Samples\clean";
        window.BrowseCommand.Execute(null);
        await WaitUntil(() => window.Problem == "This folder is not empty. Choose another one.");
        Assert.False(window.AcceptCommand.CanExecute(null));
        window.Folder = @"C:\Samples\clean\inside";
        await WaitUntil(() => window.Problem == "This folder is inside the repository clean. Choose a folder outside it.");
        window.Folder = "relative";
        await WaitUntil(() => window.Problem.StartsWith("This folder cannot be used."));
        window.Folder = "";
        await WaitUntil(() => window.Problem == "Choose a folder.");
        window.Folder = @"C:\Mine";
        window.Name = "third";
        Assert.Equal(@"C:\Mine", window.Folder);
        await WaitUntil(() => window.CanAccept);
        window.AcceptCommand.Execute(null);
        Assert.True(window.Result);

        // A normal branch does not need the folder.
        window.Folder = "relative";
        window.IsSeparate = false;
        await WaitUntil(() => window.CanAccept);

        // Before the first commit there is nothing to choose.
        await main.Repositories.OpenAsync(SampleRepositories.Folder + "brand-new");
        window = await ShowAsync(main, _ => { });
        Assert.Equal((false, false, true, "Current commit"), (window.HasCommits, window.CanChooseCheckout, window.IsCheckout, window.Base!.Name));
    }

    [Fact]
    public async Task A_branch_can_be_created_from_any_base_without_checkout()
    {
        var main = await OpenSampleAsync();
        _desktop.FillIn = w => (w.Name, w.Base, w.IsCheckout) = ("waiting", w.Bases.Single(b => b.Name == "origin/feature/git-ui"), false);
        await main.Branches.CreateCommand.ExecuteAsync(null);
        Assert.Equal(("main", "Created waiting"), (main.Session.BranchName, main.Session.Notification));
        Assert.Contains(main.Output.Lines, l => l.Text.EndsWith("git branch waiting"));
        Assert.Contains(main.Branches.Local, b => b.Name == "waiting");

        _desktop.FillIn = w => (w.Name, w.Base) = ("open", w.Bases.Single(b => b.Name == "origin/feature/git-ui"));
        await main.Branches.CreateCommand.ExecuteAsync(null);
        Assert.Equal("open", main.Session.BranchName);
        Assert.Equal("Start Git UI", main.History.Review.Commits[0].Subject);
        Assert.Empty(_desktop.Windows);
    }

    [Fact]
    public async Task Every_branch_can_be_the_base_from_its_own_menu()
    {
        var main = await OpenSampleAsync();
        var branches = main.Branches.Local.Concat(main.Branches.Remote).ToList();
        Assert.Equal(10, branches.Count);
        List<string> bases = [];
        _desktop.Accept = false;
        _desktop.FillIn = w => bases.Add($"{w.Base!.Name}, {w.Bases[0].Name} first");
        foreach (var branch in branches) await branch.CreateCommand.ExecuteAsync(null);
        Assert.Equal(branches.Select(b => $"{b.Name}, main first"), bases);

        (_desktop.Accept, _desktop.FillIn) = (true, w => w.Name = "mine");
        await main.Branches.Remote.Single(b => b.Name == "origin/feature/git-ui").CreateCommand.ExecuteAsync(null);
        Assert.Equal(("mine", "Start Git UI"), (main.Session.BranchName, main.History.Review.Commits[0].Subject));
    }

    [Fact]
    public async Task Without_another_window_the_folder_opens_in_this_one()
    {
        var main = await OpenSampleAsync();
        _desktop.CanOpenWindows = false;
        _desktop.FillIn = w => (w.Name, w.IsSeparate) = ("topic", true);
        await main.Branches.CreateCommand.ExecuteAsync(null);
        Assert.Equal((@"C:\Samples\shop-api-topic", "topic"), (main.Session.Repository, main.Session.BranchName));
        Assert.Equal((true, "Worktree of shop-api", SampleRepositories.DefaultPath), (main.Worktrees.IsWorktree, main.Worktrees.Text, main.Worktrees.Original));
        var row = main.Repositories.GetAll().Single(r => r.IsOpen);
        Assert.Equal((true, "worktree"), (row.IsWorktree, row.Icon));
        Assert.StartsWith("shop-api-topic, worktree, open", row.Summary);
        Assert.Equal("worktree", main.Explorer.Nodes.SelectMany(n => n.Children.Prepend(n)).Single(n => n.IsBold).Icon);

        // The suggestion starts from the original here too.
        Assert.Equal(@"C:\Samples\shop-api-next", (await ShowAsync(main, w => (w.Name, w.IsSeparate) = ("next", true))).Folder);

        // The branches that are open somewhere cannot be opened again, nor can their remote ones.
        Assert.Equal(["main", "topic"], main.Branches.Local.Where(b => !b.OpenSeparatelyCommand.CanExecute(null)).Select(b => b.Name));
        Assert.Equal(["origin/main"], main.Branches.Remote.Where(b => !b.CanOpenSeparately).Select(b => b.Name));

        await main.Worktrees.OpenOriginalCommand.ExecuteAsync(null);
        Assert.Equal((SampleRepositories.DefaultPath, false), (main.Session.Repository, main.Worktrees.IsWorktree));
        Assert.False(main.Worktrees.OpenOriginalCommand.CanExecute(null) || main.Worktrees.RemoveCommand.CanExecute(null));

        // An existing branch only needs a folder.
        _desktop.FillIn = w =>
        {
            Assert.Equal(("Open in separate folder", "Open", "feature/git-ui", false), (w.Title, w.Action, w.Name, w.IsNew));
            Assert.Equal(@"C:\Samples\shop-api-feature-git-ui", w.Folder);
        };
        await main.Branches.Remote.Single(b => b.Name == "origin/feature/git-ui").OpenSeparatelyCommand.ExecuteAsync(null);
        Assert.Equal(("feature/git-ui", "Tracks origin/feature/git-ui"), (main.Session.BranchName, main.Explorer.Remote));

        await main.Worktrees.RemoveCommand.ExecuteAsync(null);
        Assert.Contains(".env and node_modules", _desktop.Message);
        Assert.Equal((SampleRepositories.DefaultPath, false), (main.Session.Repository, main.Worktrees.IsWorktree));
        Assert.Equal(@"Removed C:\Samples\shop-api-feature-git-ui. The branch feature/git-ui was kept.", main.Session.Notification);
        Assert.Contains(main.Branches.Local, b => b.Name == "feature/git-ui" && b.CanOpenSeparately);
        Assert.DoesNotContain(main.Repositories.GetAll().Concat(main.Repositories.Recent), r => r.Name == "shop-api-feature-git-ui");
        Assert.Contains(main.Repositories.GetAll(), r => r.Name == "shop-api-topic");
    }

    [Fact]
    public async Task Two_windows_work_on_two_branches_of_a_real_repository()
    {
        var (_, local, _) = await _temp.CreateWithRemoteAsync();
        var folder = local + "-feature-login";
        var settings = Path.Combine(_temp.Root, "settings.json");
        var first = Create(settings);
        await first.StartAsync(local);
        _desktop.FillIn = w => (w.Name, w.IsSeparate) = ("feature/login", true);
        await first.Branches.CreateCommand.ExecuteAsync(null);
        Assert.Equal([folder], _desktop.Windows);
        Assert.Equal((local, "main", $"Opened feature/login in {folder}"), (first.Session.Repository, first.Session.BranchName, first.Session.Notification));

        var second = Create(settings);
        await second.StartAsync(folder);
        Assert.Equal((folder, "feature/login", "Worktree of local"), (second.Session.Repository, second.Session.BranchName, second.Worktrees.Text));
        Write(folder, "login.txt", "x\n");
        await second.RefreshCommand.ExecuteAsync(null);
        await first.RefreshCommand.ExecuteAsync(null);
        Assert.Equal((0, 1), (first.Changes.Count, second.Changes.Count));
        Assert.Contains(first.Repositories.GetAll(), r => r.FullPath == folder);

        // Not with new files, and not if the user says no.
        await second.Worktrees.RemoveCommand.ExecuteAsync(null);
        Assert.Equal("This folder has uncommitted changes or new files. Commit or discard them first.", second.Session.Notification);
        Assert.Equal(OutputKind.Warning, second.Output.Lines.Last(l => l.Text.Length > 0).Kind);
        Assert.Empty(_desktop.Asked);
        await second.Changes.Unstaged[0].StageCommand.ExecuteAsync(null);
        second.Changes.CommitMessage = "Add login";
        await second.Changes.CommitCommand.ExecuteAsync(null);
        _desktop.Accept = false;
        await second.Worktrees.RemoveCommand.ExecuteAsync(null);
        Assert.True(File.Exists(Path.Combine(folder, "login.txt")));
        Assert.Equal(("Remove worktree", folder), (Assert.Single(_desktop.Asked), second.Session.Repository));

        _desktop.Accept = true;
        await second.Worktrees.RemoveCommand.ExecuteAsync(null);
        Assert.False(Directory.Exists(folder));
        Assert.Equal((local, "main", false), (second.Session.Repository, second.Session.BranchName, second.Worktrees.IsWorktree));
        await first.ActivatedCommand.ExecuteAsync(null);
        Assert.Equal([local], first.Repositories.GetAll().Select(r => r.FullPath));

        // The commit is still there.
        await first.Branches.Local.Single(b => b.Name == "feature/login").SwitchCommand.ExecuteAsync(null);
        Assert.Equal("Add login", first.History.Review.Commits[0].Subject);

        // A name that Git refuses changes nothing and opens nothing.
        _desktop.FillIn = w => (w.Name, w.IsSeparate) = ("bad name", true);
        await first.Branches.CreateCommand.ExecuteAsync(null);
        Assert.Contains("not a valid branch name", first.Session.Notification);
        Assert.Single(_desktop.Windows);
    }

    [Fact]
    public async Task A_branch_in_another_folder_has_its_own_icon_and_opens_that_folder()
    {
        var (_, local, _) = await _temp.CreateWithRemoteAsync();
        var folder = local + "-topic";
        var settings = Path.Combine(_temp.Root, "settings.json");
        var main = Create(settings);
        await main.StartAsync(local);
        Assert.Equal(("branch", null), Row("main"));
        _desktop.FillIn = w => (w.Name, w.IsSeparate) = ("topic", true);
        await main.Branches.CreateCommand.ExecuteAsync(null);
        Assert.Equal(("worktree", $"Open in {folder}"), Row("topic"));
        Assert.Equal(("branch", "repo"), (Row("main").Icon, main.Worktrees.Icon));
        Assert.Equal([folder], Worktrees());

        // No git switch, which Git would refuse.
        var node = All(main.Explorer.Nodes).Single(n => n.Branch?.Name == "topic");
        Assert.Equal("worktree", node.Icon);
        await ((IAsyncRelayCommand)node.ActivateCommand!).ExecuteAsync(null);
        Assert.Equal((folder, "topic", "Repository opened"), (main.Session.Repository, main.Session.BranchName, main.Session.Notification));
        Assert.DoesNotContain(main.Output.Lines, l => l.Text.Contains("git switch") || l.Kind != OutputKind.Normal);

        // Neither can be deleted while another folder has it open. The user is told what to do instead of asked.
        await main.Branches.Local.Single(b => b.Name == "main").DeleteCommand.ExecuteAsync(null);
        CheckRefused($"Cannot delete main: it is open in {local}. Switch that folder to another branch first.");

        // From there, topic is the worktree and main is the original.
        Assert.Equal(("worktree", null), Row("topic"));
        Assert.Equal(("branch", $"Open in {local}"), Row("main"));
        Assert.Equal("worktree", main.Worktrees.Icon);
        Assert.Equal([folder], Worktrees());
        await main.Branches.Remote.Single(b => b.Name == "origin/main").SwitchCommand.ExecuteAsync(null);
        Assert.Equal((local, "main"), (main.Session.Repository, main.Session.BranchName));
        await main.Branches.Local.Single(b => b.Name == "topic").DeleteCommand.ExecuteAsync(null);
        CheckRefused($"Cannot delete topic: it is open in {folder}. Switch to it and choose Remove… at the top, then delete it.");

        // After a restart, the worktree has its icon without being opened.
        var next = Create(settings);
        await next.StartAsync(local);
        await WaitUntil(() => All(next.Explorer.Nodes).Any(n => n.Repository?.FullPath == folder && n.Icon == "worktree"));

        // Another program can open a branch in a folder before this list shows it.
        await GitAsync(local, "branch", "late");
        await next.RefreshCommand.ExecuteAsync(null);
        await GitAsync(local, "worktree", "add", local + "-late", "late");
        await next.Branches.Local.Single(b => b.Name == "late").SwitchCommand.ExecuteAsync(null);
        Assert.Equal("This branch is open in another folder, so it cannot be opened here or deleted.", next.Session.Notification);
        Assert.Equal(OutputKind.Error, next.Output.Lines.Last(l => l.Text.Length > 0).Kind);
        Assert.Equal(local + "-late", next.Branches.Local.Single(b => b.Name == "late").OtherFolder);

        // As the user is told: remove the folder, then delete the branch.
        await main.Branches.Local.Single(b => b.Name == "topic").SwitchCommand.ExecuteAsync(null);
        await main.Worktrees.RemoveCommand.ExecuteAsync(null);
        await main.Branches.Local.Single(b => b.Name == "topic").DeleteCommand.ExecuteAsync(null);
        Assert.Equal("Deleted topic", main.Session.Notification);
        Assert.DoesNotContain(main.Branches.Local, b => b.Name == "topic");

        void CheckRefused(string text)
        {
            var line = main.Output.Lines.Last(l => l.Text.Length > 0);
            Assert.Equal((text, OutputKind.Error), (main.Session.Notification, line.Kind));
            Assert.EndsWith(text, line.Text);
            Assert.Empty(_desktop.Asked);
        }

        IEnumerable<string> Worktrees() => main.Branches.Local.Concat(main.Branches.Remote).Where(b => b.IsWorktree).Select(b => b.Worktree!.FullPath);

        (string Icon, string? FolderText) Row(string name)
        {
            var row = main.Branches.Local.Single(b => b.Name == name);
            return (row.Icon, row.FolderText);
        }

        static IEnumerable<TreeNodeViewModel> All(IEnumerable<TreeNodeViewModel> nodes) => nodes.SelectMany(n => All(n.Children).Prepend(n));
    }

    /// <summary>Opens the window for a new branch and cancels it.</summary>
    private async Task<NewBranchViewModel> ShowAsync(MainViewModel main, Action<NewBranchViewModel> fillIn)
    {
        NewBranchViewModel? window = null;
        (_desktop.FillIn, _desktop.Accept) = (w =>
        {
            window = w;
            fillIn(w);
        }, false);
        await main.Branches.CreateCommand.ExecuteAsync(null);
        (_desktop.FillIn, _desktop.Accept) = (null, true);
        return window!;
    }

    private async Task<MainViewModel> OpenSampleAsync()
    {
        var main = TestServices.Create(dummy: true, desktop: _desktop).GetRequiredService<MainViewModel>();
        await main.StartAsync();
        return main;
    }

    private MainViewModel Create(string settings) =>
        TestServices.Create(dummy: false, desktop: _desktop, settingsFile: settings).GetRequiredService<MainViewModel>();

    private static async Task WaitUntil(Func<bool> condition)
    {
        for (var i = 0; i < 100 && !condition(); i++) await Task.Delay(50);
        Assert.True(condition());
    }
}
