namespace MyGit.Presentation.Changes;

/// <summary>An uncommitted file with its actions.</summary>
public class WorkingFileViewModel(FileChange change, bool staged, RepositorySession session, ChangesViewModel owner)
    : FileChangeViewModel(change, session)
{
    public bool IsStaged { get; } = staged;

    public bool IsConflicted => Change.Kind == ChangeKind.Conflicted;

    public bool CanDiscard => !IsStaged && !IsConflicted;

    public string StageText => IsStaged ? "Unstage" : IsConflicted ? "Mark as resolved" : "Stage";

    public string StageIcon => IsStaged ? "minus" : IsConflicted ? "check" : "plus";

    public IAsyncRelayCommand StageCommand { get; } = new AsyncRelayCommand(() => owner.ToggleStageAsync([change], staged));

    public IAsyncRelayCommand DiscardCommand { get; } = new AsyncRelayCommand(() => owner.DiscardAsync(change));

    public IAsyncRelayCommand UseOursCommand { get; } = new AsyncRelayCommand(() => owner.ResolveAsync(change, ConflictSide.Ours));

    public IAsyncRelayCommand UseTheirsCommand { get; } = new AsyncRelayCommand(() => owner.ResolveAsync(change, ConflictSide.Theirs));
}
