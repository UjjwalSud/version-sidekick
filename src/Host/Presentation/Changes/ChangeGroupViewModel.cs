namespace VersionSidekick.Presentation.Changes;

/// <summary>The heading of a group of uncommitted files.</summary>
public class ChangeGroupViewModel(string title, IReadOnlyList<WorkingFileViewModel> files, bool isCollapsed, string? actionText, IRelayCommand toggleCommand, IRelayCommand? actionCommand)
{
    public string Title { get; } = $"{title} ({files.Count})";

    public IReadOnlyList<WorkingFileViewModel> Files { get; } = files;

    public bool IsExpanded { get; } = !isCollapsed;

    public string? ActionText { get; } = files.Count > 0 ? actionText : null;

    public IRelayCommand ToggleCommand { get; } = toggleCommand;

    public IRelayCommand? ActionCommand { get; } = actionCommand;
}
