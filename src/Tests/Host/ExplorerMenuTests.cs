using Microsoft.Win32;
using VersionSidekick.App.Services;

namespace VersionSidekick.Tests.Host;

/// <summary>Uses a temporary registry key, never the real Explorer menu.</summary>
public sealed class ExplorerMenuTests : IDisposable
{
    private const string Program = @"D:\My apps\VersionSidekick.App.exe";
    private readonly string _root = $@"Software\VersionSidekick-tests-{Guid.NewGuid():N}";

    public void Dispose() => Registry.CurrentUser.DeleteSubKeyTree(_root, throwOnMissingSubKey: false);

    [Fact]
    public void The_item_is_added_and_removed_completely()
    {
        using var other = Registry.CurrentUser.CreateSubKey($@"{_root}\shell\Other");
        var menu = new ExplorerMenu(_root, Program);
        Assert.False(menu.IsOn);

        Assert.True(menu.Set(true));
        Assert.True(menu.IsOn);
        Assert.Equal("Open in VersionSidekick", Read(@"shell\VersionSidekick"));
        Assert.Equal($"\"{Program}\" \"%1\"", Read(@"shell\VersionSidekick\command"));
        Assert.Equal($"\"{Program}\" \"%V\"", Read(@"Background\shell\VersionSidekick\command"));

        Assert.True(menu.Set(false));
        Assert.True(menu.Set(false));
        Assert.False(menu.IsOn);
        using var shell = Registry.CurrentUser.OpenSubKey($@"{_root}\shell")!;
        Assert.Equal(["Other"], shell.GetSubKeyNames());
    }

    [Fact]
    public void After_moving_the_app_the_item_is_off_until_it_is_turned_on_again()
    {
        new ExplorerMenu(_root, Program).Set(true);
        var moved = new ExplorerMenu(_root, @"E:\Moved\VersionSidekick.App.exe");
        Assert.False(moved.IsOn);
        moved.Set(true);
        Assert.True(moved.IsOn);
        Assert.False(new ExplorerMenu(_root, Program).IsOn);
    }

    private string? Read(string key)
    {
        using var opened = Registry.CurrentUser.OpenSubKey($@"{_root}\{key}");
        return opened?.GetValue(null) as string;
    }
}
