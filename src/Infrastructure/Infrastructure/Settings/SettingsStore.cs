using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace VersionSidekick.Infrastructure.Settings;

/// <summary>
/// Keeps the settings in a JSON file, with the previous version as a backup.
/// Several windows can save at once: each save applies only its own change to the latest file.
/// </summary>
public class SettingsStore : ISettingsStore
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(2);
    private readonly string _file;
    private readonly string _lockName;

    /// <summary>Changes that could not be saved yet.</summary>
    private readonly List<Func<AppSettings, AppSettings>> _unsaved = [];
    private bool _isLoaded;

    /// <param name="file">Where the settings are kept.</param>
    /// <param name="oldFile">Settings from before the app was renamed. Copied once, if there are no newer ones, and never changed.</param>
    public SettingsStore(string file, string? oldFile = null)
    {
        _file = Path.GetFullPath(file);
        _lockName = "VersionSidekick-" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(_file.ToUpperInvariant())));
        Current = new AppSettings();
        var isRead = TryLocked(() =>
        {
            if (oldFile is not null) CopyOldSettings(oldFile);
            Current = Read().Settings;
        });
        if (!isRead) LoadProblem = "Your settings could not be read, so VersionSidekick started with its defaults. The file was not changed.";
    }

    public static string DefaultFile => InAppData("VersionSidekick");

    /// <summary>The app was called MyGit before.</summary>
    public static string OldDefaultFile => InAppData("MyGit");

    public AppSettings Current { get; private set; }

    public string? LoadProblem { get; private set; }

    private string Backup => _file + ".bak";

    public bool Update(Func<AppSettings, AppSettings> change)
    {
        _unsaved.Add(change);
        var isSaved = TryLocked(() =>
        {
            var (settings, text) = Read();
            foreach (var unsaved in _unsaved) settings = unsaved(settings);
            var newText = JsonSerializer.Serialize(settings, Options);
            if (newText != text) Save(newText);
            Current = settings;
        });
        if (isSaved) _unsaved.Clear();
        else Current = change(Current);
        return isSaved;
    }

    private static string InAppData(string folder) =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), folder, "settings.json");

    /// <summary>Runs while no other window uses the file. Returns false if the file could not be read or written.</summary>
    private bool TryLocked(Action action)
    {
        using var mutex = new Mutex(initiallyOwned: false, _lockName);
        try
        {
            if (!mutex.WaitOne(LockWait)) return false;
        }
        catch (AbandonedMutexException)
        {
            // Another window was closed while saving. The lock is ours now, and the file is never half written.
        }
        try
        {
            action();
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
        finally
        {
            mutex.ReleaseMutex();
        }
    }

    /// <summary>Reads the file. A damaged one is set aside, and replaced by what is in use or by the backup.</summary>
    /// <returns>The settings, and the text of the file they came from, if any.</returns>
    private (AppSettings Settings, string? Text) Read()
    {
        var text = ReadText(_file);
        var settings = Parse(text);
        if (settings is null)
        {
            // Moved instead of copied, so that the next save does not make it the backup.
            if (text is not null) File.Move(_file, _file + ".bad", overwrite: true);
            settings = _isLoaded ? Current : Parse(ReadText(Backup));
            if (text is not null && !_isLoaded)
            {
                LoadProblem = settings is null
                    ? "Your settings file was damaged and has no backup, so VersionSidekick started with its defaults. The damaged file was kept as settings.json.bad."
                    : "Your settings file was damaged. VersionSidekick loaded its last backup, and kept the damaged file as settings.json.bad.";
            }
            text = null;
        }
        _isLoaded = true;
        return (settings ?? new AppSettings(), text);
    }

    private void Save(string text)
    {
        var temporary = _file + ".tmp";
        Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
        // Replacing the file in one step means a crash cannot leave half a file behind.
        using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write))
        {
            stream.Write(Encoding.UTF8.GetBytes(text));
            stream.Flush(flushToDisk: true);
        }
        if (File.Exists(_file)) File.Replace(temporary, _file, Backup, ignoreMetadataErrors: true);
        else File.Move(temporary, _file);
    }

    private void CopyOldSettings(string oldFile)
    {
        if (File.Exists(_file) || File.Exists(Backup) || !File.Exists(oldFile)) return;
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

    /// <summary>Returns null if the file does not exist.</summary>
    private static string? ReadText(string file)
    {
        try
        {
            return File.ReadAllText(file);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
    }

    /// <summary>Returns null if the text is damaged.</summary>
    private static AppSettings? Parse(string? text)
    {
        try
        {
            var settings = text is null ? null : JsonSerializer.Deserialize<AppSettings>(text);
            var isComplete = settings?.RecentRepositories is { } recent && recent.All(p => p is not null)
                && settings.Repositories?.All(r => r?.Path is not null) != false;
            return isComplete ? settings : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
