namespace VersionSidekick.Presentation.Worktrees;

/// <summary>Opens branches in separate folders, and shows the strip at the top of such a folder's window.</summary>
public partial class WorktreesViewModel(RepositorySession session, IWorktreeService worktrees, RepositoriesViewModel repositories) : ScreenViewModel(session)
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Icon))]
    public partial bool IsWorktree { get; private set; }

    /// <summary>Icon of the open repository.</summary>
    public string Icon => IsWorktree ? "worktree" : "repo";

    /// <summary>Which repository this folder belongs to, such as "Worktree of shop-api".</summary>
    [ObservableProperty] public partial string Text { get; private set; } = "";

    /// <summary>The folder of that repository, or null if it is a bare one, which cannot be opened.</summary>
    [ObservableProperty] public partial string? Original { get; private set; }

    protected override IEnumerable<IRelayCommand> Commands => [OpenOriginalCommand, RemoveCommand];

    private bool HasOriginal => IsReady && Original is not null;

    public override Task LoadAsync(RepositoryStatus status)
    {
        (IsWorktree, Original) = (status.IsWorktree, status.Original);
        Text = Original is null ? "Worktree" : $"Worktree of {Path.GetFileName(Original)}";
        return Task.CompletedTask;
    }

    /// <summary>Runs the operation that creates the folder, then opens it in a window of its own.</summary>
    public async Task OpenAsync(string branch, string folder, Func<Task> create)
    {
        if (!await Session.RunAsync($"git worktree add {folder}", $"Opened {branch} in {folder}", _ => create())) return;
        if (!Session.Shell.OpenWindow(folder)) await repositories.OpenAsync(folder);
    }

    /// <summary>Opens the folder of another branch in this window.</summary>
    public Task OpenFolderAsync(string folder) => repositories.OpenAsync(folder);

    [RelayCommand(CanExecute = nameof(HasOriginal))]
    private Task OpenOriginalAsync() => OpenFolderAsync(Original!);

    [RelayCommand(CanExecute = nameof(HasOriginal))]
    private async Task RemoveAsync()
    {
        var (folder, original, branch) = (Repository, Original!, Session.BranchName);
        await Session.RunAsync($"git worktree remove {folder}", $"Removed {folder}. The branch {branch} was kept.", async ct =>
        {
            await worktrees.CheckRemoveAsync(folder, ct);
            if (!Session.Dialogs.Confirm("Remove worktree", $"Delete the folder {folder}? The branch {branch} and its commits are kept. "
                + "Everything else in the folder is deleted, also files that Git ignores, such as .env and node_modules.", "Delete folder"))
                throw new OperationCanceledException();
            await worktrees.RemoveAsync(original, folder, ct);
            await repositories.ReplaceAsync(folder, original);
        });
    }
}
