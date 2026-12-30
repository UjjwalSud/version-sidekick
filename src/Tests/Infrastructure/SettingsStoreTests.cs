using System.Diagnostics;
using VersionSidekick.Infrastructure.Repositories;
using VersionSidekick.Infrastructure.Settings;

namespace VersionSidekick.Tests.Infrastructure;

/// <summary>Saved settings must survive damage, failed saves and several windows.</summary>
public sealed class SettingsStoreTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("version-sidekick-tests-").FullName;

    private string Settings => Path.Combine(_root, "settings.json");

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void Settings_from_an_earlier_version_are_read_without_loss()
    {
        File.WriteAllText(Settings, """{ "IsDark": true, "RecentRepositories": [ "C:\\work\\shop-api" ], "FromANewerVersion": 1 }""");
        var store = new SettingsStore(Settings);
        Assert.Equal((true, true, null), (store.Current.IsDark, store.Current.IsChangesTree, store.LoadProblem));
        Assert.Equal([@"C:\work\shop-api"], store.Current.RecentRepositories);
        Assert.Null(store.Current.Repositories);
    }

    [Theory]
    [InlineData("{ \"IsDark\": tr")]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("""{ "RecentRepositories": null }""")]
    [InlineData("""{ "Repositories": [ null ] }""")]
    [InlineData("""{ "Folders": null }""")]
    public void A_damaged_file_is_set_aside_and_the_backup_is_loaded(string damaged)
    {
        var store = new SettingsStore(Settings);
        Add(store, "one");
        Add(store, "two");
        File.WriteAllText(Settings, damaged);

        var recovered = new SettingsStore(Settings);
        Assert.Contains("last backup", recovered.LoadProblem);
        Assert.Equal(["one"], Paths(recovered));
        Assert.Equal(damaged, File.ReadAllText(Settings + ".bad"));

        // The damaged file must not become the backup.
        Add(recovered, "three");
        Assert.Equal(["one", "three"], Paths(new SettingsStore(Settings)));
        File.WriteAllText(Settings, damaged);
        Assert.Equal(["one"], Paths(new SettingsStore(Settings)));
    }

    [Fact]
    public void Damage_while_the_app_runs_loses_nothing()
    {
        var store = new SettingsStore(Settings);
        Add(store, "one");
        Add(store, "two");
        File.WriteAllText(Settings, "{");
        Add(store, "three");
        Assert.Equal(["one", "two", "three"], Paths(new SettingsStore(Settings)));
    }

    [Fact]
    public void Without_a_usable_backup_the_defaults_are_used_and_the_file_is_kept()
    {
        File.WriteAllText(Settings, "{ damaged");
        File.WriteAllText(Settings + ".bak", "{ also damaged");
        var store = new SettingsStore(Settings);
        Assert.Contains("no backup", store.LoadProblem);
        Assert.Null(store.Current.Repositories);
        Assert.Equal("{ damaged", File.ReadAllText(Settings + ".bad"));
    }

    [Fact]
    public void A_missing_file_is_restored_from_the_backup()
    {
        var store = new SettingsStore(Settings);
        Add(store, "one");
        Add(store, "two");
        File.Delete(Settings);
        Assert.Equal(["one"], Paths(new SettingsStore(Settings)));
    }

    [Fact]
    public void An_unreadable_file_is_never_overwritten()
    {
        Add(new SettingsStore(Settings), "one");
        SettingsStore store;
        using (new FileStream(Settings, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            store = new SettingsStore(Settings);
            Assert.Contains("could not be read", store.LoadProblem);
            Assert.False(store.Update(s => s with { IsDark = true }));
            Assert.True(store.Current.IsDark);
        }
        Assert.Equal(["one"], Paths(new SettingsStore(Settings)));

        // The next change also saves the earlier one, and brings back what could not be read.
        Add(store, "two");
        var saved = new SettingsStore(Settings);
        Assert.Equal(["one", "two"], Paths(saved));
        Assert.True(saved.Current.IsDark);
    }

    [Fact]
    public void Two_windows_keep_each_others_changes()
    {
        var first = new SettingsStore(Settings);
        var second = new SettingsStore(Settings);
        Add(first, "one");
        Add(second, "two");
        new RecentRepositories(first).Add("one");
        new RecentRepositories(second).Add("two");
        first.Update(s => s with { ExplorerWidth = 300 });

        var saved = new SettingsStore(Settings).Current;
        Assert.Equal(["one", "two"], saved.Repositories!.Select(r => r.Path));
        Assert.Equal(["two", "one"], saved.RecentRepositories);
        Assert.Equal(300, saved.ExplorerWidth);
    }

    [Fact]
    public async Task Several_processes_saving_at_once_lose_nothing()
    {
        const int Count = 40;
        var processes = new[] { "a", "b", "c" }.Select(name => Process.Start(new ProcessStartInfo("dotnet",
            [typeof(SettingsStoreTests).Assembly.Location, Settings, name, $"{Count}"]) { CreateNoWindow = true, UseShellExecute = false })!).ToList();
        foreach (var process in processes)
        {
            await process.WaitForExitAsync();
            Assert.Equal(0, process.ExitCode);
            process.Dispose();
        }
        var paths = Paths(new SettingsStore(Settings));
        Assert.Equal(3 * Count, paths.Distinct().Count());
        Assert.Equal(3 * Count, paths.Count);
    }

    [Fact]
    public void A_file_in_use_for_a_moment_is_still_saved()
    {
        var waits = 0;
        FileStream? other = null;
        var store = new WaitingStore(Settings, () =>
        {
            // The other program is done just before the last try.
            if (++waits == 4) other!.Dispose();
        });
        Add(store, "one");
        Assert.Equal(0, waits);
        other = OpenAsOtherProgram();
        Add(store, "two");
        Assert.Equal(4, waits);
        Assert.Equal(["one", "two"], Paths(new SettingsStore(Settings)));
    }

    [Fact]
    public void A_file_that_stays_in_use_is_kept_and_saved_later()
    {
        var store = new SettingsStore(Settings);
        Add(store, "one");
        using (OpenAsOtherProgram())
        {
            Assert.False(store.Update(s => s with { Repositories = [.. s.Repositories ?? [], new RegisteredRepository("two")] }));
            Assert.Equal(["one", "two"], Paths(store));
            Assert.Equal(["one"], Paths(new SettingsStore(Settings)));
        }
        Add(store, "three");
        Assert.Equal(["one", "two", "three"], Paths(new SettingsStore(Settings)));
    }

    [Fact]
    public void Saving_the_same_settings_again_keeps_the_backup()
    {
        var store = new SettingsStore(Settings);
        Add(store, "one");
        Add(store, "two");
        Assert.True(store.Update(s => s));
        File.WriteAllText(Settings, "{");
        Assert.Equal(["one"], Paths(new SettingsStore(Settings)));
    }

    /// <summary>Others can read the file meanwhile, but not replace it.</summary>
    private FileStream OpenAsOtherProgram() => new(Settings, FileMode.Open, FileAccess.Read, FileShare.Read);

    private static void Add(SettingsStore store, string path) =>
        Assert.True(store.Update(s => s with { Repositories = [.. s.Repositories ?? [], new RegisteredRepository(path)] }));

    private static List<string> Paths(SettingsStore store) => [.. (store.Current.Repositories ?? []).Select(r => r.Path)];

    private sealed class WaitingStore(string file, Action wait) : SettingsStore(file)
    {
        protected override void WaitToRetry() => wait();
    }
}
