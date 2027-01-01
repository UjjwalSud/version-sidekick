using System.IO;
using System.Security;
using Microsoft.Win32;
using VersionSidekick.Application.Logs;
using VersionSidekick.Domain.Enums.Logs;
using VersionSidekick.Presentation.Common.Interfaces;

namespace VersionSidekick.App.Services;

/// <summary>Keeps the item in the registry, which is the only place that knows whether it is on.</summary>
/// <param name="folders">Where Windows looks for the menu items of folders, below the current user's key.</param>
/// <param name="program">Full path of this app.</param>
/// <param name="log">Where refused changes are recorded.</param>
public class ExplorerMenu(string folders, string program, IAppLog? log = null) : IExplorerMenu
{
    /// <summary>Needs no administrator rights.</summary>
    public const string UserFolders = @"Software\Classes\Directory";
    private const string Name = "VersionSidekick";

    // %1 is the folder that was clicked, %V the open folder whose empty space was clicked.
    private readonly (string Key, string Command)[] _items =
    [
        ($@"{folders}\shell\{Name}", $"\"{program}\" \"%1\""),
        ($@"{folders}\Background\shell\{Name}", $"\"{program}\" \"%V\""),
    ];

    public bool IsOn => _items.All(i =>
    {
        using var command = Registry.CurrentUser.OpenSubKey($@"{i.Key}\command");
        return i.Command.Equals(command?.GetValue(null) as string, StringComparison.OrdinalIgnoreCase);
    });

    public bool Set(bool isOn)
    {
        try
        {
            foreach (var item in _items)
            {
                if (isOn) Add(item.Key, item.Command);
                else Registry.CurrentUser.DeleteSubKeyTree(item.Key, throwOnMissingSubKey: false);
            }
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            log?.Write(LogLevel.Warning, "Change the Explorer menu", ex);
            return false;
        }
    }

    private void Add(string name, string command)
    {
        using var item = Registry.CurrentUser.CreateSubKey(name);
        item.SetValue(null, "Open in VersionSidekick");
        item.SetValue("Icon", $"\"{program}\"");
        using var action = item.CreateSubKey("command");
        action.SetValue(null, command);
    }
}
