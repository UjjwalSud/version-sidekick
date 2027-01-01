namespace VersionSidekick.Presentation.Repositories;

/// <summary>Finds the repositories in a folder, and adds the ticked ones to the list.</summary>
public partial class FindRepositoriesViewModel(RepositorySession session, IRepositoryService repositories, WorkspaceList list) : ScreenViewModel(session)
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOpen))]
    [NotifyCanExecuteChangedFor(nameof(AddCommand))]
    public partial IReadOnlyList<FoundRepositoryViewModel> Found { get; private set; } = [];

    [ObservableProperty] public partial string Title { get; private set; } = "";

    [ObservableProperty] public partial string Group { get; set; } = "";

    [ObservableProperty] public partial bool IsAllSelected { get; set; } = true;

    /// <summary>True while the results are shown instead of the list.</summary>
    public bool IsOpen => Found.Count > 0;

    protected override IEnumerable<IRelayCommand> Commands => [FindCommand, AddCommand];

    private bool IsIdle => !Session.IsBusy;

    public override Task LoadAsync(RepositoryStatus status) => Task.CompletedTask;

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private async Task FindAsync()
    {
        if (Session.Dialogs.PickFolder("Find repositories in this folder") is not { } folder) return;
        IReadOnlyList<string> paths = [];
        await Session.RunAsync($"Find repositories in {folder}", () => Describe(paths.Count), async ct =>
        {
            var found = await repositories.FindRepositoriesAsync(folder, Session.CreateProgress(), ct);
            paths = [.. found.Where(p => !list.Contains(p)).Order(StringComparer.CurrentCultureIgnoreCase)];
        }, canCancel: true);
        if (paths.Count == 0) return;
        Title = $"{Describe(paths.Count)} in {folder}";
        Group = "";
        IsAllSelected = true;
        Found = [.. paths.Select(p => new FoundRepositoryViewModel(p))];
    }

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private async Task AddAsync()
    {
        var paths = Found.Where(f => f.IsSelected).Select(f => f.FullPath).ToList();
        if (paths.Count == 0)
        {
            Session.Notify("Tick at least one repository.");
            return;
        }
        List<string> added = [];
        var failed = 0;
        await Session.RunAsync("Add repositories", () => failed == 0 ? $"Added {Count(added.Count)}"
            : new OperationResult($"Added {Count(added.Count)}. {failed} could not be opened.", OutputKind.Error), async ct =>
        {
            foreach (var path in paths)
            {
                try
                {
                    added.Add(await repositories.OpenAsync(path, ct));
                }
                catch (GitException ex)
                {
                    failed++;
                    Session.Record($"Add {path}", ex);
                    Session.Write($"{path}: {ex.Message}", ErrorText.KindOf(ex));
                }
            }
            list.Add(added, Group);
        });
        Close();
    }

    [RelayCommand]
    private void Close() => Found = [];

    partial void OnIsAllSelectedChanged(bool value)
    {
        foreach (var repository in Found) repository.IsSelected = value;
    }

    private static string Describe(int count) => count == 0 ? "No new repositories found" : $"Found {Count(count)}";

    private static string Count(int count) => count == 1 ? "1 repository" : $"{count} repositories";
}
