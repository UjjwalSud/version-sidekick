using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using Microsoft.Win32;
using VersionSidekick.Application.Logs;
using VersionSidekick.Domain.Enums.Logs;
using VersionSidekick.Presentation.Common;
using VersionSidekick.Presentation.Common.Interfaces;

namespace VersionSidekick.App.Services;

/// <summary>Other programs and the clipboard.</summary>
/// <param name="canOpenWindows">False on sample data, which another window would not have.</param>
/// <param name="log">Where programs that do not start are recorded.</param>
public class ShellService(bool canOpenWindows, IAppLog log) : IShellService
{
    private const string AppPaths = @"Software\Microsoft\Windows\CurrentVersion\App Paths\";
    private const string VisualStudioCode = "Code.exe";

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
        editor ??= FindProgram(VisualStudioCode) ?? "notepad.exe";
        return File.Exists(path) && Run(new ProcessStartInfo(editor) { ArgumentList = { path } });
    }

    public bool OpenFolder(string path, FolderTool tool)
    {
        if (tool == FolderTool.Terminal)
        {
            // The folder is the working folder, because Terminal gives some characters in its arguments a meaning.
            var terminal = FindProgram("wt.exe") is { } program
                ? new ProcessStartInfo(program) { ArgumentList = { "-d", "." } }
                : new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"));
            terminal.WorkingDirectory = path;
            return Run(terminal);
        }
        if (FindProgram(tool == FolderTool.VisualStudio ? "devenv.exe" : VisualStudioCode) is not { } editor) return false;
        var target = tool == FolderTool.VisualStudio ? FindSolution(path) ?? path : path;
        return Run(new ProcessStartInfo(editor) { ArgumentList = { target } });
    }

    public bool OpenWindow(string repository) => canOpenWindows && Run(new ProcessStartInfo(Environment.ProcessPath!) { ArgumentList = { repository } });

    public void CopyText(string text)
    {
        try
        {
            Clipboard.SetText(text);
        }
        catch (COMException ex)
        {
            // Another program is holding the clipboard. The user can copy again.
            log.Write(LogLevel.Warning, "Copy to the clipboard", ex);
        }
    }

    /// <summary>The solution in the top folder, or null if there is none or more than one.</summary>
    private static string? FindSolution(string folder)
    {
        try
        {
            var solutions = Directory.EnumerateFiles(folder).Where(f => Path.GetExtension(f).ToLowerInvariant() is ".sln" or ".slnx").Take(2).ToList();
            return solutions.Count == 1 ? solutions[0] : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Where Windows has registered a program, or null if it is not installed.</summary>
    private static string? FindProgram(string name)
    {
        foreach (var root in new[] { Registry.CurrentUser, Registry.LocalMachine })
        {
            using var key = root.OpenSubKey(AppPaths + name);
            if (key?.GetValue(null) is string path && File.Exists(path.Trim('"'))) return path.Trim('"');
        }
        return null;
    }

    private bool Run(ProcessStartInfo program)
    {
        program.UseShellExecute = false;
        try
        {
            Process.Start(program)?.Dispose();
            return true;
        }
        catch (Win32Exception ex)
        {
            log.Write(LogLevel.Warning, $"Start {program.FileName}", ex);
            return false;
        }
    }

    private static void Start(string arguments) => Process.Start("explorer.exe", arguments)?.Dispose();
}
