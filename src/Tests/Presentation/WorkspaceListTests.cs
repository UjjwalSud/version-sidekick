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
    public void Groups_exist_only_while_they_are_used()
    {
        _settings.Current = new AppSettings { Repositories = [new("one", "Contoso"), new("two", "Fabrikam"), new("three")] };
        _list.SetGroup("three", "contoso");
        Assert.Equal(["Contoso", "Fabrikam"], _list.GetGroups());
        _list.RenameGroup("Contoso", "CONTOSO");
        Assert.Equal(["CONTOSO", "Fabrikam"], _list.GetGroups());
        _list.RenameGroup("Fabrikam", "contoso");
        Assert.Equal(["CONTOSO"], _list.GetGroups());
        _list.RenameGroup("contoso", null);
        Assert.Empty(_list.GetGroups());
        Assert.Equal(3, _list.GetAll().Count);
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
        _settings.Current = new AppSettings { Repositories = [new("one"), new("two", "Contoso", IsPinned: true), new("three")] };
        _list.MoveBefore("THREE", "one");
        Assert.Equal(["three", "one", "two"], Paths());
        _list.MoveBefore("three", null);
        Assert.Equal(["one", "two", "three"], Paths());
        Assert.Equal(new RegisteredRepository("two", "Contoso", false, true), _list.GetAll()[1]);

        // Removed meanwhile, or dropped in its own place.
        _list.MoveBefore("gone", "one");
        _list.MoveBefore("one", "gone");
        _list.MoveBefore("one", "ONE");
        _list.MoveBefore("one", "two");
        Assert.Equal(["one", "two", "three"], Paths());

        _list.MoveBy("one", 1);
        Assert.Equal(["two", "one", "three"], Paths());
        _list.MoveBy("three", -1);
        Assert.Equal(["two", "three", "one"], Paths());
        Assert.False(_list.CanMoveBy("two", -1) || _list.CanMoveBy("one", 1) || _list.CanMoveBy("gone", 1) || _list.CanMoveBy("gone", -1));
        _list.MoveBy("one", 1);
        _list.Add(["new", "two"]);
        Assert.Equal(["two", "three", "one", "new"], Paths());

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
