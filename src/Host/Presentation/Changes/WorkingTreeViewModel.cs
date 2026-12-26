namespace VersionSidekick.Presentation.Changes;

/// <summary>The Working tree document: compares the file selected in Git Changes.</summary>
public class WorkingTreeViewModel(RepositorySession session, ChangesViewModel changes) : DocumentViewModel(session, "Working tree", "file")
{
    public ChangesViewModel Changes { get; } = changes;

    public override Task LoadAsync(RepositoryStatus status) => Task.CompletedTask;
}
