using VersionSidekick.Presentation.Common;

namespace VersionSidekick.Tests.Common;

/// <summary>Stands in for the dialogs, Explorer, clipboard and theme of the desktop app.</summary>
public sealed class FakeDesktop : IDialogService, IShellService, IThemeService
{
    public bool Accept { get; set; } = true;

    public string? Input { get; set; }

    public string? Folder { get; set; }

    public string? OpenedIn { get; private set; }

    /// <summary>The program that is not installed.</summary>
    public FolderTool? Missing { get; set; }

    public (string Path, FolderTool Tool)? OpenedFolder { get; private set; }

    public List<string> Asked { get; } = [];

    public string? Message { get; private set; }

    public string? Copied { get; private set; }

    public bool IsDark { get; private set; }

    public void ShowAbout() => Asked.Add("About");

    public bool Confirm(string title, string message, string action)
    {
        Asked.Add(title);
        Message = message;
        return Accept;
    }

    public string? Prompt(string title, string label, string action) => Input;

    public string? PickFolder(string title) => Folder;

    public bool OpenInExplorer(string path) => Directory.Exists(path);

    public string? PickProgram(string title) => @"C:\Tools\editor.exe";

    public bool OpenInEditor(string path, string? editor)
    {
        OpenedIn = editor;
        return File.Exists(path);
    }

    public bool OpenFolder(string path, FolderTool tool)
    {
        if (tool == Missing) return false;
        OpenedFolder = (path, tool);
        return true;
    }

    public void CopyText(string text) => Copied = text;

    public void Apply(bool dark) => IsDark = dark;
}
