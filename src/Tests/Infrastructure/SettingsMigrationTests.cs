using VersionSidekick.Infrastructure.Settings;

namespace VersionSidekick.Tests.Infrastructure;

/// <summary>Settings saved before the app was renamed must not be lost.</summary>
public sealed class SettingsMigrationTests : IDisposable
{
    private const string OldSettings = """{ "IsDark": true, "ExplorerWidth": 300, "RecentRepositories": [ "C:\\work\\shop-api" ] }""";
    private readonly string _root = Directory.CreateTempSubdirectory("version-sidekick-tests-").FullName;

    private string OldFile => Path.Combine(_root, "Old", "settings.json");

    private string NewFile => Path.Combine(_root, "New", "settings.json");

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void Old_settings_are_copied_once_and_left_unchanged()
    {
        Write(OldFile, OldSettings);
        var store = new SettingsStore(NewFile, OldFile);
        Assert.True(store.Current.IsDark);
        Assert.Equal(300, store.Current.ExplorerWidth);
        Assert.Equal([@"C:\work\shop-api"], store.Current.RecentRepositories);
        Assert.True(File.Exists(NewFile));

        store.Update(s => s with { IsDark = false });
        Assert.False(new SettingsStore(NewFile, OldFile).Current.IsDark);
        Assert.Equal(OldSettings, File.ReadAllText(OldFile));
    }

    [Fact]
    public void Newer_settings_always_win()
    {
        Write(OldFile, OldSettings);
        Write(NewFile, """{ "ExplorerWidth": 200 }""");
        var settings = new SettingsStore(NewFile, OldFile).Current;
        Assert.False(settings.IsDark);
        Assert.Equal(200, settings.ExplorerWidth);
    }

    [Fact]
    public void Missing_or_damaged_old_settings_give_the_defaults()
    {
        Assert.Equal(new AppSettings().ExplorerWidth, new SettingsStore(NewFile, OldFile).Current.ExplorerWidth);
        Assert.False(File.Exists(NewFile));

        Write(OldFile, "{ damaged");
        Assert.False(new SettingsStore(NewFile, OldFile).Current.IsDark);
        Assert.Equal("{ damaged", File.ReadAllText(OldFile));
    }

    [Fact]
    public void Old_settings_that_cannot_be_read_do_not_stop_the_app()
    {
        Write(OldFile, OldSettings);
        using (new FileStream(OldFile, FileMode.Open, FileAccess.Read, FileShare.None))
            Assert.False(new SettingsStore(NewFile, OldFile).Current.IsDark);
        Assert.True(new SettingsStore(NewFile, OldFile).Current.IsDark);
    }

    [Fact]
    public void App_looks_in_the_old_and_new_folders()
    {
        Assert.EndsWith(@"\VersionSidekick\settings.json", SettingsStore.DefaultFile);
        Assert.EndsWith(@"\MyGit\settings.json", SettingsStore.OldDefaultFile);
    }

    private static void Write(string file, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }
}
