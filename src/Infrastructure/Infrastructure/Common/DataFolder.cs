namespace VersionSidekick.Infrastructure.Common;

/// <summary>The folder for everything the app saves.</summary>
public static class DataFolder
{
    private const string Name = "Data";

    /// <summary>
    /// The <c>Data</c> folder next to the program, created if needed.
    /// If it cannot be written to, the user's local application data folder.
    /// </summary>
    public static string Find() => Find(AppContext.BaseDirectory,
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VersionSidekick"));

    public static string Find(string programFolder, string fallback)
    {
        var folder = Path.Combine(programFolder, Name);
        return CanWrite(folder) ? folder : fallback;
    }

    /// <summary>Windows has no reliable way to ask, so this creates a file that deletes itself.</summary>
    private static bool CanWrite(string folder)
    {
        try
        {
            Directory.CreateDirectory(folder);
            using var file = new FileStream(Path.Combine(folder, Path.GetRandomFileName()), FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
