namespace VersionSidekick.Presentation.Common.Interfaces;

/// <summary>The app's item in the right-click menu of folders in Windows Explorer. Implemented by the desktop app.</summary>
public interface IExplorerMenu
{
    /// <summary>True if the item starts this copy of the app.</summary>
    bool IsOn { get; }

    /// <summary>Adds or removes the item, for the current user only. Returns false if Windows does not allow it.</summary>
    bool Set(bool isOn);
}
