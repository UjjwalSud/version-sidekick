namespace VersionSidekick.Presentation.Changes;

/// <summary>An uncommitted file with its actions.</summary>
public partial class WorkingFileViewModel(FileChange change, bool staged, RepositorySession session, ChangesViewModel owner)
    : FileChangeViewModel(change, session)
{
    public bool IsStaged { get; } = staged;

    public bool IsFile => true;

    public bool IsFolder => false;

    /// <summary>Space before the name, in pixels.</summary>
    [ObservableProperty] public partial double Indent { get; set; }

    /// <summary>The folder, or empty in the tree, where the rows above show it.</summary>
    [ObservableProperty] public partial string FolderText { get; set; } = "";

    /// <summary>Read out by screen readers.</summary>
    public string Summary => $"{Path}, {(IsConflicted ? "conflict" : Change.Kind == ChangeKind.Untracked ? "new" : Change.Kind.ToString().ToLowerInvariant())}";

    public bool IsConflicted => Change.Kind == ChangeKind.Conflicted;

    public bool CanDiscard => !IsStaged && !IsConflicted;

    public string StageText => IsStaged ? "Unstage" : IsConflicted ? "Mark as resolved" : "Stage";

    public string StageIcon => IsStaged ? "minus" : IsConflicted ? "check" : "plus";

    /// <summary>In a rebase Git swaps the two sides, so the labels say whose version each one is.</summary>
    public string OursText { get; } = owner.Operation == PausedOperation.Rebase ? "Use the updated branch's version (ours)" : "Use the current version (ours)";

    public string TheirsText { get; } = owner.Operation == PausedOperation.Rebase ? "Use my commit's version (theirs)" : "Use the incoming version (theirs)";

    public IAsyncRelayCommand StageCommand { get; } = new AsyncRelayCommand(() => owner.ToggleStageAsync([change], staged));

    public IAsyncRelayCommand DiscardCommand { get; } = new AsyncRelayCommand(() => owner.DiscardAsync([change]));

    public IAsyncRelayCommand UseOursCommand { get; } = new AsyncRelayCommand(() => owner.ResolveAsync(change, ConflictSide.Ours));

    public IAsyncRelayCommand UseTheirsCommand { get; } = new AsyncRelayCommand(() => owner.ResolveAsync(change, ConflictSide.Theirs));
}
