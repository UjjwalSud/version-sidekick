namespace VersionSidekick.Presentation.Common;

/// <summary>A file or folder with its context-menu actions.</summary>
public partial class PathViewModel(string fullPath, RepositorySession session, bool isFile = false)
{
    public string FullPath { get; } = fullPath;

    public bool IsFile { get; } = isFile;

    [RelayCommand]
    private void OpenInEditor()
    {
        if (!session.Shell.OpenInEditor(FullPath, session.Settings.Current.Editor)) session.Notify($"Could not open {FullPath}");
    }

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
