using Microsoft.Extensions.DependencyInjection;
using VersionSidekick.Presentation.Explorer;
using VersionSidekick.Presentation.Output;
using VersionSidekick.Presentation.Repositories;
using VersionSidekick.Presentation.Shell;
using static VersionSidekick.Tests.Common.TempRepositories;

namespace VersionSidekick.Tests.Presentation;

/// <summary>The repository list on real, temporary repositories with local remotes.</summary>
public sealed class LiveWorkspaceTests : IDisposable
{
    private readonly TempRepositories _temp = new();
    private readonly FakeDesktop _desktop = new();
    private readonly List<ServiceProvider> _services = [];

    private string SettingsFile => Path.Combine(_temp.Root, "settings.json");

    public void Dispose()
    {
        foreach (var services in _services) services.Dispose();
        _temp.Dispose();
    }

    [Fact]
    public async Task Every_kind_of_repository_shows_its_own_status()
    {
        var (remote, local, other) = await _temp.CreateWithRemoteAsync();
        await CommitFileAsync(other, "theirs.txt", "x", "Theirs");
        await GitAsync(other, "push");
        await GitAsync(other, "switch", "-c", "topic", "--no-track");
        await CommitFileAsync(other, "topic.txt", "x", "Topic");
        await CommitFileAsync(local, "mine.txt", "x", "Mine");
        Write(local, "mine.txt", "changed");
        Write(local, "new.txt", "x");
        await GitAsync(local, "add", "mine.txt");
        Write(local, "mine.txt", "changed again"); // Staged and unstaged, but one file.

        var empty = await _temp.CreateAsync("empty");
        var notes = await _temp.CreateAsync("notes");
        await CommitFileAsync(notes, "a.txt", "a", "First");
        var detached = await _temp.CreateAsync("detached");
        await CommitFileAsync(detached, "a.txt", "a", "First");
        await GitAsync(detached, "switch", "--detach");
        var former = Directory.CreateDirectory(Path.Combine(notes, "former")).FullName; // Lies inside another repository.
        var failing = Path.Combine(_temp.Root, "failing");
        await GitAsync(_temp.Root, "clone", remote, failing);
        await GitAsync(failing, "remote", "set-url", "origin", "../nowhere.git");
        var missing = Path.Combine(_temp.Root, "missing");

        var main = Create();
        main.Repositories.List.Add([local, other, empty, notes, detached, former, failing, missing]);
        await main.Repositories.RefreshShownAsync();
        Assert.Equal(("main", "↓ 0  ↑ 1", "2 changes"), Texts(main, "local"));
        Assert.Equal(("topic", "Not published · ↑ 1", "Clean"), Texts(main, "other"));
        Assert.Equal(("main", "Not published", "Clean"), Texts(main, "empty"));
        Assert.Equal(("main", "Not published", "Clean"), Texts(main, "notes"));
        Assert.Equal(("Detached HEAD", "", "Clean"), Texts(main, "detached"));
        Assert.Equal("This folder is not a Git repository.", Row(main, "former").Problem);
        Assert.Equal("Folder not found", Row(main, "missing").Problem);

        await main.Repositories.FetchAllCommand.ExecuteAsync(null);
        Assert.Equal("Fetched 2 of 8. 3 failed, 3 have no remote.", main.Session.Notification);
        Assert.Equal(("Fetched", "↓ 1  ↑ 1"), (Row(main, "local").FetchText, Row(main, "local").SyncText));
        Assert.Equal(("Failed", "No remote", "Failed"), (Row(main, "failing").FetchText, Row(main, "notes").FetchText, Row(main, "missing").FetchText));
        Assert.Null(main.Session.Repository);
    }

    [Fact]
    public async Task Cancelling_stops_a_stalled_fetch_and_skips_the_rest()
    {
        var (_, local, other) = await _temp.CreateWithRemoteAsync();
        await GitAsync(other, "config", "remote.origin.uploadpack", "sleep 20; git-upload-pack");
        var third = Path.Combine(_temp.Root, "third");
        await GitAsync(_temp.Root, "clone", "remote.git", "third");
        var main = Create();
        main.Repositories.List.Add([local, other, third]);

        var fetch = main.Repositories.FetchAllCommand.ExecuteAsync(null);
        await WaitUntil(() => Row(main, "other").FetchText == "Fetching…");
        await Task.Delay(300);
        main.Sync.CancelCommand.Execute(null);
        await fetch.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal("Cancelled. Fetched 1 of 3.", main.Session.Notification);
        Assert.Equal(("Fetched", "Skipped", "Skipped"), (Row(main, "local").FetchText, Row(main, "other").FetchText, Row(main, "third").FetchText));
    }

    [Fact]
    public async Task The_list_survives_a_restart_and_a_move_without_touching_the_files()
    {
        var work = Directory.CreateDirectory(Path.Combine(_temp.Root, "work")).FullName;
        var shop = await _temp.CreateAsync(@"work\shop");
        var tools = await _temp.CreateAsync(@"work\tools");
        Write(shop, "src/a.txt", "a");

        var main = Create();
        _desktop.Folder = work;
        await main.Repositories.Finder.FindCommand.ExecuteAsync(null);
        main.Repositories.Finder.Group = "Contoso";
        await main.Repositories.Finder.AddCommand.ExecuteAsync(null);
        main.Repositories.List.SetFavourite(shop, true);
        main.Repositories.List.SetPinned(shop, true);

        // A subfolder, or another spelling, leads to the same entry.
        await main.Repositories.OpenAsync(Path.Combine(shop, "src"));
        await main.Repositories.OpenAsync(shop.ToUpperInvariant() + @"\");
        Assert.Equal(2, main.Repositories.List.GetAll().Count);

        Directory.Move(shop, shop + "-moved");
        var restarted = Create();
        await restarted.Repositories.RefreshShownAsync();
        var row = Row(restarted, "shop");
        Assert.Equal("Folder not found", row.Problem);
        _desktop.Folder = shop + "-moved";
        await row.LocateCommand.ExecuteAsync(null);
        var entry = Row(restarted, "shop-moved").Entry;
        Assert.Equal(("Contoso", true, true), (entry.Group, entry.IsFavourite, entry.IsPinned));
        Assert.Equal("1 change", Row(restarted, "shop-moved").ChangesText);

        await restarted.Repositories.RemoveAsync(Row(restarted, "tools"));
        Assert.True(Directory.Exists(Path.Combine(tools, ".git")));

        // The first window sees what the other one saved when it shows the list again.
        Assert.Contains(main.Repositories.GetAll(), r => r.Name == "tools");
        await main.Repositories.RefreshShownAsync();
        Assert.Equal(["shop-moved"], main.Repositories.GetAll().Select(r => r.Name));
        Assert.DoesNotContain("change", File.ReadAllText(SettingsFile), StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_order_and_folders_in_the_explorer_are_kept_and_shared_with_other_windows()
    {
        var paths = new List<string>();
        foreach (var name in new[] { "one", "two", "three" }) paths.Add(await _temp.CreateAsync(name));
        var first = Create();
        first.Repositories.List.Add(paths);
        await first.Repositories.OpenAsync(paths[0]);
        var second = Create();
        await second.Repositories.OpenAsync(paths[1]);
        Assert.Equal(["one", "two", "three"], Titles(second));

        first.Explorer.MoveCommand.Execute(new NodeMove(first.Explorer.Nodes[2], null, first.Explorer.Nodes[0]));
        Assert.Equal(["three", "one", "two"], Titles(first));
        await second.ActivatedCommand.ExecuteAsync(null);
        Assert.Equal(["three", "one", "two"], Titles(second));
        Assert.Equal(["three", "one", "two"], Titles(Create()));

        // Folders too, with an empty one.
        second.Repositories.List.AddFolder("Shop");
        second.Repositories.List.AddFolder("Empty");
        second.Explorer.MoveCommand.Execute(new NodeMove(second.Explorer.Nodes.Single(n => n.Title == "one"), second.Explorer.Nodes[0], null));
        await first.ActivatedCommand.ExecuteAsync(null);
        foreach (var main in new[] { second, first, Create() })
        {
            Assert.Equal(["Shop", "Empty", "three", "two"], Titles(main));
            Assert.Equal("one", Assert.Single(main.Explorer.Nodes[0].Children).Title);
        }

        static IEnumerable<string> Titles(MainViewModel main) => main.Explorer.Nodes.Select(n => n.Title);
    }

    [Fact]
    public async Task Damaged_settings_are_reported_at_the_start()
    {
        File.WriteAllText(SettingsFile, "{");
        var main = Create();
        await main.StartAsync();
        Assert.StartsWith("Your settings file was damaged", main.Session.Notification);
        Assert.Contains(main.Output.Lines, l => l.Text.Contains("settings.json.bad") && l.Kind == OutputKind.Warning);
    }

    private static (string, string, string) Texts(MainViewModel main, string name) => (Row(main, name).Branch, Row(main, name).SyncText, Row(main, name).ChangesText);

    private static RepositoryViewModel Row(MainViewModel main, string name) => main.Repositories.GetAll().Single(r => r.Name == name);

    private MainViewModel Create()
    {
        var services = TestServices.Create(dummy: false, desktop: _desktop, settingsFile: SettingsFile);
        _services.Add(services);
        return services.GetRequiredService<MainViewModel>();
    }

    private static async Task WaitUntil(Func<bool> condition)
    {
        for (var i = 0; i < 100 && !condition(); i++) await Task.Delay(50);
        Assert.True(condition());
    }
}
