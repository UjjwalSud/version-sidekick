using VersionSidekick.Infrastructure.Settings;

namespace VersionSidekick.Tests;

/// <summary>Lets a test start this assembly as another window that saves settings at the same time.</summary>
public static class Program
{
    /// <param name="args">The settings file, a name, and the number of repositories to add.</param>
    public static int Main(string[] args)
    {
        var store = new SettingsStore(args[0]);
        var isSaved = true;
        for (var i = 0; i < int.Parse(args[2]); i++)
        {
            var path = $"{args[1]}{i}";
            isSaved = store.Update(s => s with { Repositories = [.. s.Repositories ?? [], new RegisteredRepository(path)] });
        }
        // On a busy computer a save can wait too long for the other windows. The next save must then include it.
        for (var i = 0; i < 10 && !isSaved; i++) isSaved = store.Update(s => s);
        return isSaved ? 0 : 1;
    }
}
