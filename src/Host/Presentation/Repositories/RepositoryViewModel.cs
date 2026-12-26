namespace VersionSidekick.Presentation.Repositories;

/// <summary>A recent repository with its actions.</summary>
public class RepositoryViewModel(string path, RepositorySession session, RepositoriesViewModel owner)
{
    public string Name { get; } = Path.GetFileName(path);

    public string FullPath { get; } = path;

    public bool IsOpen { get; } = path.Equals(session.Repository, StringComparison.OrdinalIgnoreCase);

    public PathViewModel Location { get; } = new(path, session);

    public IAsyncRelayCommand OpenCommand { get; } = new AsyncRelayCommand(() => owner.OpenAsync(path));

    public IRelayCommand RemoveCommand { get; } = new RelayCommand(() => owner.Remove(path));
}
