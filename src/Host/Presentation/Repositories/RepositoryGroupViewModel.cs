namespace VersionSidekick.Presentation.Repositories;

/// <summary>The heading of a group of repositories. The name is empty for repositories without a group.</summary>
public partial class RepositoryGroupViewModel(string name, RepositorySession session, RepositoriesViewModel owner) : ObservableObject
{
    public string Name { get; } = name;

    public bool IsGroup => true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Summary))]
    public partial string Title { get; private set; } = "";

    /// <summary>Read out by screen readers.</summary>
    public string Summary => $"Group {Title}";

    /// <summary>The group's repositories that match the filter.</summary>
    [ObservableProperty] public partial IReadOnlyList<RepositoryViewModel> Repositories { get; private set; } = [];

    [ObservableProperty] public partial bool IsExpanded { get; set; } = true;

    public IEnumerable<IRelayCommand> SessionCommands => [FetchCommand];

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

    [RelayCommand(CanExecute = nameof(HasName))]
    private void Rename()
    {
        if (session.Dialogs.Prompt("Rename group", $"New name for {Name}:", "Rename") is { Length: > 0 } newName) owner.List.RenameGroup(Name, newName);
    }

    [RelayCommand(CanExecute = nameof(HasName))]
    private void Remove()
    {
        if (session.Dialogs.Confirm("Remove group", $"The repositories in {Name} stay in the list, without a group.", "Remove group"))
            owner.List.RenameGroup(Name, null);
    }
}
