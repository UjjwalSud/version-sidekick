namespace VersionSidekick.Presentation.Changes;

/// <summary>A changed file as shown in a list.</summary>
public class FileChangeViewModel(FileChange change, RepositorySession session) : ObservableObject
{
    public FileChange Change { get; } = change;

    public string Name { get; } = change.Path.TrimEnd('/').Split('/')[^1];

    public string Path => Change.Path;

    public FileType Type { get; } = FileType.For(change.Path);

    /// <summary>One letter, as Git shows it.</summary>
    public string Flag => Change.Kind switch
    {
        ChangeKind.Added or ChangeKind.Untracked => "A",
        ChangeKind.Deleted => "D",
        ChangeKind.Renamed => "R",
        ChangeKind.Conflicted => "!",
        _ => "M",
    };

    public PathViewModel Location { get; } = session.CreatePath(change.Path);
}
