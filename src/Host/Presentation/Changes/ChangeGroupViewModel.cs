namespace VersionSidekick.Presentation.Changes;

/// <summary>The heading of a section of uncommitted files: conflicts, staged or not staged.</summary>
/// <param name="count">Number of files in the section, also those that the filter hides.</param>
public class ChangeGroupViewModel(string title, IReadOnlyList<WorkingFileViewModel> files, int count, bool isExpanded, string? actionText,
    IRelayCommand toggleCommand, IRelayCommand? actionCommand)
{
    public string Key { get; } = title;

    public string Title { get; } = files.Count == count ? $"{title} ({count})" : $"{title} ({files.Count} of {count})";

    public string Summary => Title;

    public bool IsFile => false;

    public bool IsFolder => false;

    public bool IsExpanded { get; } = isExpanded;

    public string? ActionText { get; } = files.Count > 0 ? actionText : null;

    public IRelayCommand ToggleCommand { get; } = toggleCommand;

    public IRelayCommand? ActionCommand { get; } = actionCommand;
}
