# Publishing

Creates one folder with everything the app needs, .NET included. There is no installer. The user still needs Windows (64-bit) and Git for Windows.

## Publish

1. Set `Version` in `src/Directory.Build.props`. The About window shows it.
2. In Visual Studio, right-click the **App** project, then choose **Publish**, **FolderProfile** and **Publish**. Or run this from the repository root:

   ```
   dotnet publish src/Host/App -p:PublishProfile=FolderProfile
   ```

3. The result is `src/Host/App/bin/VersionSidekick/`, about 142 MB. Delete this folder before publishing a new version, so that no old files stay in it.

The licences of the app, .NET and the packages are added automatically.

## Use and share

- **Copy the folder before starting the app.** Otherwise the app creates its `Data` folder in the published files.
- Start `VersionSidekick.App.exe`.
- **Share only a fresh copy.** `Data` lists the user's repository paths, and contains the [application log](Local-Setup.md#application-log).
- Windows may warn about an unknown publisher, because the files are not signed.

## Windows Explorer menu

Settings can add **Open in VersionSidekick** to the right-click menu of folders. It is off until the user turns it on.

- **Turn it on in the copy that you use**, not in the published files. The menu starts the program from where it was when you turned it on.
- **After moving the app,** the setting shows Off. Turn it on again.
- **Before deleting the app,** turn it off. Otherwise the menu item stays and does nothing.
- **On Windows 11** the item is under **Show more options**, or `Shift`+right-click.

## Update

Close the app, then copy the new files over the old ones. The published files contain no `Data` folder, so the user's settings stay. The Explorer menu also keeps working, because the path is the same.

Where settings are saved is described in [Local Setup](Local-Setup.md#where-settings-are-saved).
