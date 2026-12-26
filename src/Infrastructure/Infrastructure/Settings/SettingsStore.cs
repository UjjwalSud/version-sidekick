using System.Text.Json;

namespace VersionSidekick.Infrastructure.Settings;

/// <summary>Keeps the settings in a JSON file.</summary>
public class SettingsStore : ISettingsStore
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    private readonly string _file;

    /// <param name="file">Where the settings are kept.</param>
    /// <param name="oldFile">Settings from before the app was renamed. Copied once, if there are no newer ones, and never changed.</param>
    public SettingsStore(string file, string? oldFile = null)
    {
        _file = file;
        if (oldFile is not null) CopyOldSettings(oldFile);
        Current = Load();
    }

    public static string DefaultFile => InAppData("VersionSidekick");

    /// <summary>The app was called MyGit before.</summary>
    public static string OldDefaultFile => InAppData("MyGit");

    public AppSettings Current { get; private set; }

    public void Update(Func<AppSettings, AppSettings> change)
    {
        Current = change(Current);
        try
        {
            // Replacing the file in one step means a crash cannot leave half a file behind.
            Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
            File.WriteAllText(_file + ".tmp", JsonSerializer.Serialize(Current, Options));
            File.Move(_file + ".tmp", _file, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Not worth interrupting the user: the settings still apply until the app closes.
        }
    }

    private static string InAppData(string folder) =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), folder, "settings.json");

    private void CopyOldSettings(string oldFile)
    {
        if (File.Exists(_file) || !File.Exists(oldFile)) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
            File.Copy(oldFile, _file + ".tmp", overwrite: true);
            File.Move(_file + ".tmp", _file);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The app starts with its defaults. The old file is still there.
        }
    }

    private AppSettings Load()
    {
        try
        {
            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(_file)) ?? new AppSettings();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return new AppSettings();
        }
    }
}
