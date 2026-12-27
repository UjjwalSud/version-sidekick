namespace VersionSidekick.Tests.Common;

/// <summary>Stands in for the dialogs, Explorer, clipboard and theme of the desktop app.</summary>
public sealed class FakeDesktop : IDialogService, IShellService, IThemeService
{
    public bool Accept { get; set; } = true;

    public string? Input { get; set; }

    public string? Folder { get; set; }

    public string? OpenedIn { get; private set; }

    public List<string> Asked { get; } = [];

    public string? Copied { get; private set; }

    public bool IsDark { get; private set; }

    public void ShowAbout() => Asked.Add("About");

    public bool Confirm(string title, string message, string action)
    {
        Asked.Add(title);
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

    public void CopyText(string text) => Copied = text;

    public void Apply(bool dark) => IsDark = dark;
}
