namespace VersionSidekick.Presentation.Stashes;

/// <summary>The Stashes document.</summary>
public partial class StashesViewModel(RepositorySession session, IStashService stashes, DiffSettings settings)
    : DocumentViewModel(session, "Stashes", "stash", canClose: true)
{
    private string? _repository;

    public DiffViewModel Diff { get; } = new(session, settings);

    [ObservableProperty] public partial IReadOnlyList<StashViewModel> Stashes { get; private set; } = [];
    [ObservableProperty] public partial StashViewModel? Selected { get; set; }
    [ObservableProperty] public partial bool IsEmpty { get; private set; } = true;

    protected override IEnumerable<IRelayCommand> Commands => [SaveCommand];

    public override async Task LoadAsync(RepositoryStatus status)
    {
        var stashList = await stashes.GetStashesAsync(Repository);
        if (_repository == Repository && stashList.SequenceEqual(Stashes.Select(s => s.Stash))) return;
        _repository = Repository;
        Stashes = [.. stashList.Select(s => new StashViewModel(s, this))];
        IsEmpty = Stashes.Count == 0;
        Selected = Stashes.FirstOrDefault();
        if (IsEmpty) Diff.Clear();
    }

    public async Task ApplyAsync(Stash stash, bool drop) =>
        await Session.RunAsync(drop ? "git stash pop" : "git stash apply", "Stash applied", _ => stashes.ApplyStashAsync(Repository, stash, drop));

    public async Task DropAsync(Stash stash)
    {
        if (Session.Dialogs.Confirm("Drop stash", $"\"{stash.Message}\" will be permanently lost.", "Drop"))
            await Session.RunAsync("git stash drop", "Stash dropped", _ => stashes.DropStashAsync(Repository, stash));
    }

    [RelayCommand(CanExecute = nameof(IsReady))]
    private async Task SaveAsync()
    {
        if (Session.Status is { Staged.Count: 0, Unstaged.Count: 0 }) Session.Notify("There are no changes to stash");
        else if (Session.Dialogs.Prompt("Stash changes", "Describe the changes you are setting aside:", "Stash") is { } message)
            await Session.RunAsync("git stash push", "Changes stashed",
                _ => stashes.SaveStashAsync(Repository, message.Length > 0 ? message : $"WIP on {Session.BranchName}", includeUntracked: true));
    }

    partial void OnSelectedChanged(StashViewModel? value)
    {
        if (value is not null)
            _ = Diff.ShowAllAsync(value.Title, "Parent commit", "Stash", ct => stashes.GetStashDiffAsync(Repository, value.Stash, ct));
    }
}
