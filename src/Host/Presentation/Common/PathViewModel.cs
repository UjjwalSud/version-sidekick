namespace MyGit.Presentation.Common;

/// <summary>A file or folder with its context-menu actions.</summary>
public partial class PathViewModel(string fullPath, RepositorySession session)
{
    public string FullPath { get; } = fullPath;

    [RelayCommand]
    private void OpenInExplorer()
    {
        if (!session.Shell.OpenInExplorer(FullPath)) session.Notify($"Location not found: {FullPath}");
    }

    [RelayCommand]
    private void Copy()
    {
        session.Shell.CopyText(FullPath);
        session.Notify("Path copied");
    }
}
