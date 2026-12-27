using VersionSidekick.Infrastructure.Settings;

namespace VersionSidekick.Tests;

/// <summary>Lets a test start this assembly as another window that saves settings at the same time.</summary>
public static class Program
{
    /// <param name="args">The settings file, a name, and the number of repositories to add.</param>
    public static int Main(string[] args)
    {
        var store = new SettingsStore(args[0]);
        var saved = Enumerable.Range(0, int.Parse(args[2]))
            .Count(i => store.Update(s => s with { Repositories = [.. s.Repositories ?? [], new RegisteredRepository($"{args[1]}{i}")] }));
        return saved == int.Parse(args[2]) ? 0 : 1;
    }
}
