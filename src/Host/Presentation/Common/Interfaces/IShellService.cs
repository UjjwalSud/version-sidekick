namespace MyGit.Presentation.Common.Interfaces;

/// <summary>Windows features. Implemented by the desktop app.</summary>
public interface IShellService
{
    /// <summary>Opens a folder, or selects a file, in Windows Explorer. Returns false if it does not exist.</summary>
    bool OpenInExplorer(string path);

    void CopyText(string text);
}
