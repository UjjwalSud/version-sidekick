namespace VersionSidekick.Presentation.Changes;

/// <summary>A folder with uncommitted files. Its actions affect the files shown in it, including those in its subfolders.</summary>
public class ChangeFolderViewModel(string key, ChangeFolder folder, IReadOnlyList<WorkingFileViewModel> files, double indent, bool isExpanded,
    RepositorySession session, ChangesViewModel owner)
{
    private readonly bool _isStaged = files[0].IsStaged;

    /// <summary>Identifies the folder within its section.</summary>
    public string Key { get; } = key;

    public string Name { get; } = folder.Name.Replace('/', '\\');

    public string Path { get; } = folder.Path;

    public string Summary => $"Folder {Name}, {Count}";

    public bool IsFile => false;

    public bool IsFolder => true;

    public double Indent { get; } = indent;

    public bool IsExpanded { get; } = isExpanded;

    /// <summary>Each conflict must be resolved by itself.</summary>
    public bool CanStage { get; } = !files[0].IsConflicted;

    public bool CanDiscard { get; } = files[0].CanDiscard;

    public string StageText => $"{(_isStaged ? "Unstage" : "Stage")} {Count}";

    public string StageIcon => _isStaged ? "minus" : "plus";

    public string DiscardText => $"Discard {Count}…";

    public PathViewModel Location { get; } = session.CreatePath(folder.Path);

    public IRelayCommand ToggleCommand { get; } = new RelayCommand(() => owner.Toggle(key));

    public IAsyncRelayCommand StageCommand { get; } = new AsyncRelayCommand(() => owner.ToggleStageAsync([.. files.Select(f => f.Change)], files[0].IsStaged));

    public IAsyncRelayCommand DiscardCommand { get; } = new AsyncRelayCommand(() => owner.DiscardAsync([.. files.Select(f => f.Change)], folder.Path));

    private string Count => files.Count == 1 ? "1 file" : $"{files.Count} files";
}
