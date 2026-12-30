using Microsoft.Win32;
using VersionSidekick.App.Views.Branches;
using VersionSidekick.App.Views.Dialogs;
using VersionSidekick.Presentation.Branches;
using VersionSidekick.Presentation.Common.Interfaces;
using VersionSidekick.Presentation.Dialogs;

namespace VersionSidekick.App.Services;

/// <summary>Shows dialogs over the main window.</summary>
public class DialogService : IDialogService
{
    public bool Confirm(string title, string message, string action) =>
        Show(new DialogViewModel(title, message, action, hasInput: false));

    public string? Prompt(string title, string label, string action)
    {
        var dialog = new DialogViewModel(title, label, action, hasInput: true);
        return Show(dialog) ? dialog.Input.Trim() : null;
    }

    public bool ShowNewBranch(NewBranchViewModel branch) =>
        new NewBranchWindow { DataContext = branch, Owner = System.Windows.Application.Current.MainWindow }.ShowDialog() == true;

    public string? PickFolder(string title)
    {
        var dialog = new OpenFolderDialog { Title = title };
        return dialog.ShowDialog() == true ? dialog.FolderName : null;
    }

    public string? PickProgram(string title)
    {
        var dialog = new OpenFileDialog { Title = title, Filter = "Programs|*.exe" };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public void ShowAbout() => new AboutWindow { DataContext = new AboutViewModel(), Owner = System.Windows.Application.Current.MainWindow }.ShowDialog();

    private static bool Show(DialogViewModel viewModel) =>
        new DialogWindow { DataContext = viewModel, Owner = System.Windows.Application.Current.MainWindow }.ShowDialog() == true;
}
