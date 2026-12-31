using VersionSidekick.Presentation.Branches;
using VersionSidekick.Presentation.Common;

namespace VersionSidekick.Tests.Common;

/// <summary>Stands in for the dialogs, Explorer, clipboard and theme of the desktop app.</summary>
public sealed class FakeDesktop : IDialogService, IShellService, IThemeService, IExplorerMenu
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

    public Theme Theme { get; private set; }

    public bool IsOn { get; private set; }

    /// <summary>Whether Windows allows changes to the Explorer menu.</summary>
    public bool CanChangeMenu { get; set; } = true;

    public bool Set(bool isOn)
    {
        if (CanChangeMenu) IsOn = isOn;
        return CanChangeMenu;
    }

    /// <summary>Fills in the window for a new branch. Without it, only the name is entered, from <see cref="Input"/>.</summary>
    public Action<NewBranchViewModel>? FillIn { get; set; }

    /// <summary>The repositories opened in another window.</summary>
    public List<string> Windows { get; } = [];

    public bool CanOpenWindows { get; set; } = true;

    public bool ShowNewBranch(NewBranchViewModel branch)
    {
        if (FillIn is not null) FillIn(branch);
        else branch.Name = Input ?? "";
        // The folder is checked in the background.
        return Accept && SpinWait.SpinUntil(() => branch.CanAccept, TimeSpan.FromSeconds(5));
    }

    public bool OpenWindow(string repository)
    {
        if (CanOpenWindows) Windows.Add(repository);
        return CanOpenWindows;
    }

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

    public void Apply(Theme theme) => Theme = theme;
}
