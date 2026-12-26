namespace VersionSidekick.Presentation.Common.Interfaces;

/// <summary>Windows features. Implemented by the desktop app.</summary>
public interface IShellService
{
    /// <summary>Opens a folder, or selects a file, in Windows Explorer. Returns false if it does not exist.</summary>
    bool OpenInExplorer(string path);

    /// <summary>Opens a file in the chosen editor, or a default one if null. Returns false if either is missing.</summary>
    bool OpenInEditor(string path, string? editor);

    void CopyText(string text);
}
