using VersionSidekick.Infrastructure.Dummy.Repositories;
using VersionSidekick.Presentation.Repositories;

namespace VersionSidekick.Tests.Presentation;

/// <summary>The saved repository list.</summary>
public class WorkspaceListTests
{
    private readonly MemorySettings _settings = new();
    private readonly WorkspaceList _list;

    public WorkspaceListTests() => _list = new(_settings, new DummyRecentRepositories());

    [Fact]
    public void The_first_list_comes_from_the_recent_repositories()
    {
        var recent = new DummyRecentRepositories().GetAll();
        Assert.Equal(recent, _list.GetAll().Select(r => r.Path));
        _list.Add([recent[0]]);
        Assert.Equal(recent, _settings.Current.Repositories!.Select(r => r.Path));

        // Once set up, an empty list stays empty.
        foreach (var path in recent) _list.Remove(path);
        Assert.Empty(_list.GetAll());
        Assert.NotNull(_settings.Current.Repositories);
    }

    [Fact]
    public void The_same_repository_is_listed_once()
    {
        _settings.Current = new AppSettings { Repositories = [new(@"C:\Work\one", "First"), new(@"c:\work\ONE", "Second")] };
        Assert.Equal("First", Assert.Single(_list.GetAll()).Group);
        _list.Add([@"C:\WORK\one", @"C:\Work\two"], " Second ");
        Assert.Equal([(@"C:\Work\one", "First"), (@"C:\Work\two", "Second")], _list.GetAll().Select(r => (r.Path, r.Group)));
    }

    [Fact]
    public void Folders_have_their_own_order_and_can_be_empty()
    {
        // As saved by an earlier version, which had groups and no folders.
        _settings.Current = new AppSettings { Repositories = [new("one", "Fabrikam"), new("two", "Contoso"), new("three")] };
        Assert.Equal(["Contoso", "Fabrikam"], _list.GetFolders());

        _list.Move("three", " contoso ", null);
        Assert.Equal("Contoso", _list.GetAll()[^1].Group);
        _list.RenameFolder("Contoso", "CONTOSO");
        Assert.Equal(["CONTOSO", "Fabrikam"], _list.GetFolders());
        Assert.Equal(["Fabrikam", "CONTOSO", "CONTOSO"], _list.GetAll().Select(r => r.Group));

        Assert.True(_list.AddFolder(" Empty "));
        Assert.False(_list.AddFolder("EMPTY"));
        _list.MoveFolder("empty", "CONTOSO");
        _list.MoveFolderBy("Fabrikam", -1);
        Assert.Equal(["Empty", "Fabrikam", "CONTOSO"], _list.GetFolders());
        Assert.False(_list.CanMoveFolderBy("Empty", -1) || _list.CanMoveFolderBy("CONTOSO", 1) || _list.CanMoveFolderBy("gone", 1));
        _list.MoveFolder("Empty", null);
        _list.MoveFolder("Empty", "gone");
        _list.MoveFolder("gone", null);
        _list.MoveFolderBy("Fabrikam", 1);
        Assert.Equal(["CONTOSO", "Fabrikam", "Empty"], _list.GetFolders());

        // A folder stays when its last repository leaves, and renaming one to another joins them.
        _list.Move("one", null, null);
        Assert.Equal(["CONTOSO", "Fabrikam", "Empty"], _list.GetFolders());
        _list.RenameFolder("CONTOSO", "empty");
        Assert.Equal(["Empty", "Fabrikam"], _list.GetFolders());
        _list.RemoveFolder("Empty");
        Assert.Equal(["Fabrikam"], _list.GetFolders());
        Assert.Equal(["Fabrikam"], _settings.Current.Folders);
        Assert.Equal(["two", "three", "one"], _list.GetAll().Select(r => r.Path));
        Assert.All(_list.GetAll(), r => Assert.Null(r.Group));
    }

    [Fact]
    public void Moving_a_repository_keeps_the_users_choices()
    {
        _settings.Current = new AppSettings { Repositories = [new("old", "Contoso", IsFavourite: true, IsPinned: true)] };
        _list.Relocate("OLD", "new");
        Assert.Equal(new RegisteredRepository("new", "Contoso", true, true), Assert.Single(_list.GetAll()));
    }

    [Fact]
    public void The_order_is_the_users_own()
    {
        _settings.Current = new AppSettings { Repositories = [new("one"), new("two", null, IsPinned: true), new("three")] };
        _list.Move("THREE", null, "one");
        Assert.Equal(["three", "one", "two"], Paths());
        _list.Move("three", null, null);
        Assert.Equal(["one", "two", "three"], Paths());
        Assert.True(_list.GetAll()[1].IsPinned);

        // Removed meanwhile, or dropped in its own place.
        _list.Move("gone", null, "one");
        _list.Move("one", null, "gone");
        _list.Move("one", null, "ONE");
        _list.Move("one", null, "two");
        Assert.Equal(["one", "two", "three"], Paths());

        _list.MoveBy("one", 1);
        Assert.Equal(["two", "one", "three"], Paths());
        _list.MoveBy("three", -1);
        Assert.Equal(["two", "three", "one"], Paths());
        Assert.False(_list.CanMoveBy("two", -1) || _list.CanMoveBy("one", 1) || _list.CanMoveBy("gone", 1) || _list.CanMoveBy("gone", -1));
        _list.MoveBy("one", 1);
        _list.Add(["new", "two"]);
        Assert.Equal(["two", "three", "one", "new"], Paths());

        // Up and down stay in the folder, whatever is between.
        _list.Move("two", "Contoso", "two");
        _list.Move("two", "Contoso", "three");
        _list.Move("new", "Contoso", null);
        Assert.True(_list.CanMoveBy("two", 1) && _list.CanMoveBy("one", -1));
        Assert.False(_list.CanMoveBy("three", -1) || _list.CanMoveBy("one", 1) || _list.CanMoveBy("new", 1));
        _list.MoveBy("two", 1);
        Assert.Equal(["new", "two"], _list.GetAll().Where(r => r.Group == "Contoso").Select(r => r.Path));
        Assert.Equal(["three", "one"], _list.GetAll().Where(r => r.Group is null).Select(r => r.Path));

        IEnumerable<string> Paths() => _list.GetAll().Select(r => r.Path);
    }

    [Fact]
    public void A_change_that_cannot_be_saved_is_reported_and_kept()
    {
        bool? saved = null;
        _list.Changed += s => saved = s;
        _settings.CanSave = false;
        _list.Add(["new"]);
        Assert.False(saved);
        Assert.True(_list.Contains("new"));
    }

    private sealed class MemorySettings : ISettingsStore
    {
        public AppSettings Current { get; set; } = new();

        public string? LoadProblem => null;

        public bool CanSave { get; set; } = true;

        public bool Update(Func<AppSettings, AppSettings> change)
        {
            Current = change(Current);
            return CanSave;
        }
    }
}
