using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using MyGit.Presentation.Common.Interfaces;

namespace MyGit.App.Services;

/// <summary>Windows Explorer and the clipboard.</summary>
public class ShellService : IShellService
{
    public bool OpenInExplorer(string path)
    {
        if (Directory.Exists(path)) Start($"\"{path}\"");
        else if (File.Exists(path)) Start($"/select,\"{path}\"");
        else return false;
        return true;
    }

    public void CopyText(string text)
    {
        try
        {
            Clipboard.SetText(text);
        }
        catch (COMException)
        {
            // Another program is holding the clipboard. The user can copy again.
        }
    }

    private static void Start(string arguments) => Process.Start("explorer.exe", arguments)?.Dispose();
}
