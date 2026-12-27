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
    private void OpenIn(FolderTool tool)
    {
        var name = tool switch
        {
            FolderTool.VisualStudio => "Visual Studio",
            FolderTool.VisualStudioCode => "VS Code",
            _ => "Terminal",
        };
        if (!Directory.Exists(FullPath)) session.Notify($"Location not found: {FullPath}");
        else if (!session.Shell.OpenFolder(FullPath, tool)) session.Notify($"{name} could not be started. Check that it is installed.");
    }

    [RelayCommand]
    private void Copy()
    {
        session.Shell.CopyText(FullPath);
        session.Notify("Path copied");
    }
}
