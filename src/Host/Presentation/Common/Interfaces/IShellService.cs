namespace VersionSidekick.Presentation.Common.Interfaces;

/// <summary>Windows features. Implemented by the desktop app.</summary>
public interface IShellService
{
    /// <summary>Opens a folder, or selects a file, in Windows Explorer. Returns false if it does not exist.</summary>
    bool OpenInExplorer(string path);

    /// <summary>Opens a file in the chosen editor, or a default one if null. Returns false if either is missing.</summary>
    bool OpenInEditor(string path, string? editor);

    /// <summary>Opens a folder in another program. Returns false if the program is missing.</summary>
    bool OpenFolder(string path, FolderTool tool);

    /// <summary>Opens a repository in another window of this app. Returns false if that is not possible.</summary>
    bool OpenWindow(string repository);

    void CopyText(string text);
}
