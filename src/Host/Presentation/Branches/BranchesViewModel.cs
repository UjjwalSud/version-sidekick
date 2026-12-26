namespace VersionSidekick.Presentation.Branches;

/// <summary>Local and remote branches, used by the explorer and the branch picker.</summary>
public partial class BranchesViewModel(RepositorySession session, IBranchService branches) : ScreenViewModel(session)
{
    private IReadOnlyList<BranchViewModel> _all = [];

    [ObservableProperty] public partial string Search { get; set; } = "";
    [ObservableProperty] public partial IReadOnlyList<BranchViewModel> Local { get; private set; } = [];
    [ObservableProperty] public partial IReadOnlyList<BranchViewModel> Remote { get; private set; } = [];

    protected override IEnumerable<IRelayCommand> Commands => [CreateCommand];

    public override async Task LoadAsync(RepositoryStatus status)
    {
        _all = [.. (await branches.GetBranchesAsync(Repository)).Select(b => new BranchViewModel(b, this))];
        Filter();
    }

    public IReadOnlyList<BranchViewModel> Find(string text, bool remote) =>
        [.. _all.Where(b => b.IsRemote == remote && b.Name.Contains(text.Trim(), StringComparison.OrdinalIgnoreCase))];

    public async Task SwitchAsync(Branch branch)
    {
        if (!branch.IsCurrent)
            await Session.RunAsync($"git switch {branch.Name}", $"Switched to {branch.Name}", _ => branches.SwitchBranchAsync(Repository, branch));
    }

    public async Task MergeAsync(Branch branch)
    {
        if (Session.Dialogs.Confirm("Merge branch", $"Merge {branch.Name} into {Session.BranchName}?", "Merge"))
            await Session.RunAsync($"git merge {branch.Name}", $"Merged {branch.Name}", _ => branches.MergeAsync(Repository, branch));
    }

    public async Task DeleteAsync(Branch branch)
    {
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

    [RelayCommand(CanExecute = nameof(IsReady))]
    private async Task CreateAsync()
    {
        if (Session.Dialogs.Prompt("New branch", $"Name of the new branch, starting from {Session.BranchName}:", "Create") is { Length: > 0 } name)
            await Session.RunAsync($"git switch -c {name}", $"Created {name}", _ => branches.CreateBranchAsync(Repository, name));
    }

    partial void OnSearchChanged(string value) => Filter();

    private void Filter()
    {
        Local = Find(Search, remote: false);
        Remote = Find(Search, remote: true);
    }
}
