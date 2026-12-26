using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using VersionSidekick.Presentation.Common.Interfaces;

namespace VersionSidekick.App.Services;

/// <summary>Windows Explorer and the clipboard.</summary>
public class ShellService : IShellService
{
    private const string VisualStudioCode = @"Microsoft VS Code\Code.exe";
    private static readonly string[] DefaultEditors =
    [
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", VisualStudioCode),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), VisualStudioCode),
    ];

    public bool OpenInExplorer(string path)
    {
        if (Directory.Exists(path)) Start($"\"{path}\"");
        else if (File.Exists(path)) Start($"/select,\"{path}\"");
        else return false;
        return true;
    }

    public bool OpenInEditor(string path, string? editor)
    {
        // Never let Windows choose the program: it would run a script instead of opening it.
        editor ??= DefaultEditors.FirstOrDefault(File.Exists) ?? "notepad.exe";
        if (!File.Exists(path)) return false;
        try
        {
            Process.Start(new ProcessStartInfo(editor) { ArgumentList = { path }, UseShellExecute = false })?.Dispose();
            return true;
        }
        catch (Win32Exception)
        {
            return false;
        }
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
