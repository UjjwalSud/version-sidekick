namespace VersionSidekick.Presentation.Branches;

/// <summary>Local and remote branches, used by the explorer and the branch picker.</summary>
public partial class BranchesViewModel(RepositorySession session, IBranchService branches, IWorktreeService worktrees, WorktreesViewModel worktreeWindows)
    : ScreenViewModel(session)
{
    private IReadOnlyList<BranchViewModel> _all = [];

    [ObservableProperty] public partial string Search { get; set; } = "";
    [ObservableProperty] public partial IReadOnlyList<BranchViewModel> Local { get; private set; } = [];
    [ObservableProperty] public partial IReadOnlyList<BranchViewModel> Remote { get; private set; } = [];

    protected override IEnumerable<IRelayCommand> Commands => [CreateCommand];

    public override async Task LoadAsync(RepositoryStatus status)
    {
        var all = await branches.GetBranchesAsync(Repository);
        var checkedOut = all.Where(b => b.Folder is not null || b.IsCurrent).ToDictionary(b => b.Name);
        _all = [.. all.Select(Show)];
        Filter();

        BranchViewModel Show(Branch branch)
        {
            // A remote branch is opened through the local one of that name.
            var open = checkedOut.GetValueOrDefault(branch.IsRemote ? BranchNameHelper.WithoutRemote(branch.Name) : branch.Name);
            var otherFolder = open is { IsCurrent: false } ? open.Folder : null;
            var isWorktree = branch.IsCurrent ? status.IsWorktree
                : !branch.IsRemote && otherFolder is not null && !otherFolder.Equals(status.Original, StringComparison.OrdinalIgnoreCase);
            var worktree = isWorktree ? new PathViewModel(otherFolder ?? Repository, Session) : null;
            return new BranchViewModel(branch, otherFolder, worktree, open is null, this);
        }
    }

    public IReadOnlyList<BranchViewModel> Find(string text, bool remote) =>
        [.. _all.Where(b => b.IsRemote == remote && b.Name.Contains(text.Trim(), StringComparison.OrdinalIgnoreCase))];

    /// <summary>Switches to a branch. One that another folder has checked out is shown by opening that folder, because Git allows only one.</summary>
    public async Task SwitchAsync(Branch branch, string? otherFolder)
    {
        if (otherFolder is not null)
            await worktreeWindows.OpenFolderAsync(otherFolder);
        else if (!branch.IsCurrent)
            await Session.RunAsync($"git switch {branch.Name}", $"Switched to {branch.Name}", _ => branches.SwitchBranchAsync(Repository, branch));
    }

    public async Task MergeAsync(Branch branch)
    {
        if (Session.Dialogs.Confirm("Merge branch", $"Merge {branch.Name} into {Session.BranchName}?", "Merge"))
            await Session.RunAsync($"git merge {branch.Name}", $"Merged {branch.Name}", _ => branches.MergeAsync(Repository, branch));
    }

    /// <summary>Deletes a branch. One that another folder has checked out is refused, as Git does, but with what to do first.</summary>
    public async Task DeleteAsync(Branch branch, string? otherFolder, bool isWorktree)
    {
        if (otherFolder is not null && !branch.IsRemote)
        {
            var text = $"Cannot delete {branch.Name}: it is open in {otherFolder}. "
                + (isWorktree ? "Switch to it and choose Remove… at the top, then delete it." : "Switch that folder to another branch first.");
            Session.Write(text, OutputKind.Error);
            Session.Notify(text);
            return;
        }
        var place = branch.IsRemote ? "the remote, for everyone" : "this computer";
        if (!Session.Dialogs.Confirm("Delete branch", $"Delete {branch.Name} from {place}?", "Delete")) return;
        await Session.RunAsync(branch.IsRemote ? $"git push --delete {branch.Name}" : $"git branch -d {branch.Name}", $"Deleted {branch.Name}", async ct =>
        {
            try
            {
                await branches.DeleteBranchAsync(Repository, branch, ct: ct);
            }
            catch (GitException ex) when (ex.Kind == GitErrorKind.BranchNotMerged)
            {
                if (!Session.Dialogs.Confirm("Branch not merged", $"{branch.Name} has commits that are not merged. They will be lost.", "Delete anyway"))
                    throw new OperationCanceledException();
                await branches.DeleteBranchAsync(Repository, branch, force: true, ct);
            }
        }, canCancel: branch.IsRemote);
    }

    /// <summary>Opens a branch in a folder and window of its own.</summary>
    public async Task OpenSeparatelyAsync(Branch branch)
    {
        if (!IsReady) return;
        var name = branch.IsRemote ? BranchNameHelper.WithoutRemote(branch.Name) : branch.Name;
        var window = new NewBranchViewModel(Session, worktrees, name);
        if (!Session.Dialogs.ShowNewBranch(window)) return;
        var folder = window.Folder.Trim();
        await worktreeWindows.OpenAsync(name, folder, () => worktrees.AddAsync(Repository, folder, branch));
    }

    [RelayCommand(CanExecute = nameof(IsReady))]
    private Task CreateAsync() => CreateFromAsync(null);

    /// <summary>Creates a branch. The window suggests the given base, or the current branch if null.</summary>
    public async Task CreateFromAsync(Branch? start)
    {
        if (!IsReady) return;
        var current = _all.FirstOrDefault(b => b.IsCurrent);
        BaseBranchViewModel[] bases =
        [
            current is null ? new BaseBranchViewModel("Current commit", null) : new BaseBranchViewModel(current.Name, current.Branch),
            .. _all.Where(b => b != current).Select(b => new BaseBranchViewModel(b.Name, b.Branch)),
        ];
        var window = new NewBranchViewModel(Session, worktrees, bases, bases.FirstOrDefault(b => start is not null && b.Branch == start) ?? bases[0]);
        if (!Session.Dialogs.ShowNewBranch(window)) return;
        var (name, chosen, folder) = (window.Name.Trim(), window.Base?.Branch, window.Folder.Trim());
        if (window.IsSeparate) await worktreeWindows.OpenAsync(name, folder, () => worktrees.AddNewBranchAsync(Repository, folder, name, chosen));
        else await Session.RunAsync(window.IsCheckout ? $"git switch -c {name}" : $"git branch {name}", $"Created {name}",
            _ => branches.CreateBranchAsync(Repository, name, chosen, window.IsCheckout));
    }

    partial void OnSearchChanged(string value) => Filter();

    private void Filter()
    {
        Local = Find(Search, remote: false);
        Remote = Find(Search, remote: true);
    }
}
