namespace VersionSidekick.Presentation.Repositories;

/// <summary>The heading of a folder in the Repositories document. The name is empty for repositories without a folder.</summary>
public partial class RepositoryGroupViewModel(string name, RepositorySession session, RepositoriesViewModel owner) : ObservableObject
{
    public string Name { get; } = name;

    public bool IsGroup => true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Summary))]
    public partial string Title { get; private set; } = "";

    /// <summary>Read out by screen readers.</summary>
    public string Summary => $"Folder {Title}";

    /// <summary>The folder's repositories that match the filter.</summary>
    [ObservableProperty] public partial IReadOnlyList<RepositoryViewModel> Repositories { get; private set; } = [];

    [ObservableProperty] public partial bool IsExpanded { get; set; } = true;

    public IEnumerable<IRelayCommand> SessionCommands => [FetchCommand, PullCommand];

    private bool IsIdle => !session.IsBusy;

    private bool HasName => Name.Length > 0;

    public void Show(IReadOnlyList<RepositoryViewModel> repositories, string unnamedTitle)
    {
        Repositories = repositories;
        Title = $"{(HasName ? Name : unnamedTitle)} ({repositories.Count})";
    }

    [RelayCommand]
    private void Toggle()
    {
        IsExpanded = !IsExpanded;
        owner.Build();
    }

    [RelayCommand]
    private Task RefreshAsync() => owner.RefreshAsync(Repositories);

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private Task FetchAsync() => owner.FetchAsync(Repositories);

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private Task PullAsync() => owner.PullAsync(Repositories);

    [RelayCommand(CanExecute = nameof(HasName))]
    private void Rename() => owner.RenameFolder(Name);

    [RelayCommand(CanExecute = nameof(HasName))]
    private void Remove() => owner.RemoveFolder(Name);
}
