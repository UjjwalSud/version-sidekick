namespace VersionSidekick.Presentation.Repositories;

/// <summary>A folder in the explorer, with all its repositories.</summary>
public partial class FolderViewModel(string name, IReadOnlyList<RepositoryViewModel> repositories, RepositorySession session, RepositoriesViewModel owner) : ObservableObject
{
    public string Name { get; } = name;

    /// <summary>The incoming commits of all repositories, such as "↓5", or empty.</summary>
    public string Track => repositories.Sum(r => r.Incoming) is > 0 and var count ? $"↓{count}" : "";

    /// <summary>Commands that must wait for the operation in progress.</summary>
    public IEnumerable<IRelayCommand> SessionCommands => [FetchCommand, PullCommand];

    private bool CanSync => !session.IsBusy && repositories.Count > 0;

    private bool CanMoveUp => owner.List.CanMoveFolderBy(Name, -1);

    private bool CanMoveDown => owner.List.CanMoveFolderBy(Name, 1);

    [RelayCommand(CanExecute = nameof(CanSync))]
    private Task FetchAsync() => owner.FetchAsync(repositories);

    [RelayCommand(CanExecute = nameof(CanSync))]
    private Task PullAsync() => owner.PullAsync(repositories);

    [RelayCommand(CanExecute = nameof(CanMoveUp))]
    private void MoveUp() => owner.List.MoveFolderBy(Name, -1);

    [RelayCommand(CanExecute = nameof(CanMoveDown))]
    private void MoveDown() => owner.List.MoveFolderBy(Name, 1);

    [RelayCommand]
    private void New() => owner.NewFolderCommand.Execute(null);

    [RelayCommand]
    private void Rename() => owner.RenameFolder(Name);

    [RelayCommand]
    private void Remove() => owner.RemoveFolder(Name);
}
