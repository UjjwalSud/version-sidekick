namespace VersionSidekick.Presentation.Common.Interfaces;

/// <summary>Asks the user something. Implemented by the desktop app.</summary>
public interface IDialogService
{
    bool Confirm(string title, string message, string action);

    /// <summary>Returns the entered text, or null if the user cancelled.</summary>
    string? Prompt(string title, string label, string action);

    /// <summary>Asks for a new branch, or the folder for an existing one. Returns false if the user cancelled.</summary>
    bool ShowNewBranch(NewBranchViewModel branch);

    /// <summary>Returns the chosen folder, or null if the user cancelled.</summary>
    string? PickFolder(string title);

    /// <summary>Returns the chosen program, or null if the user cancelled.</summary>
    string? PickProgram(string title);

    void ShowAbout();
}
