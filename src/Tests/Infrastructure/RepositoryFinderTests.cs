using System.Diagnostics;
using System.Security.AccessControl;
using System.Security.Principal;
using VersionSidekick.Infrastructure.Repositories;
using static VersionSidekick.Tests.Common.TempRepositories;

namespace VersionSidekick.Tests.Infrastructure;

public sealed class RepositoryFinderTests : LiveServices
{
    [Fact]
    public async Task Finds_repositories_and_worktrees_but_not_what_is_inside_them()
    {
        var work = Folder("work");
        var shop = await Temp.CreateAsync(@"work\clients\shop");
        await CommitFileAsync(shop, "a.txt", "a", "First");
        await Temp.CreateAsync(@"work\clients\shop\vendor\inner");
        var worktree = Path.Combine(work, "shop hotfix");
        await GitAsync(shop, "worktree", "add", "-b", "hotfix", worktree);
        await GitAsync(work, "init", "--bare", "server.git");
        Folder(@"work\only a name\.git");
        var hidden = new DirectoryInfo(await Temp.CreateAsync(@"work\hidden"));
        hidden.Attributes |= FileAttributes.Hidden;

        var progress = new List<string>();
        Assert.Equal([shop, worktree], (await Repositories.FindRepositoriesAsync(work, new Callback(progress.Add))).Order());
        Assert.Equal($"Searching {work}", progress[0]);
        Assert.Equal([shop], await Repositories.FindRepositoriesAsync(shop));
        Assert.Equal(worktree, await Repositories.OpenAsync(worktree));
    }

    [Fact]
    public async Task Looks_six_levels_deep()
    {
        var work = Folder("work");
        var deep = await Temp.CreateAsync(@"work\1\2\3\4\5\six");
        await Temp.CreateAsync(@"work\1\2\3\4\5\6\seven");
        Assert.Equal([deep], await Repositories.FindRepositoriesAsync(work));
    }

    [Fact]
    public async Task Links_are_not_followed()
    {
        var work = Folder("work");
        var repo = await Temp.CreateAsync(@"work\repo");
        await Temp.CreateAsync(@"elsewhere\other");
        await LinkAsync(Path.Combine(work, "link"), Path.Combine(Temp.Root, "elsewhere"));
        await LinkAsync(Path.Combine(work, "circle"), work);
        try
        {
            Assert.Equal([repo], await Repositories.FindRepositoriesAsync(work));
        }
        finally
        {
            // Removes the links only, so that cleaning up does not follow them.
            Directory.Delete(Path.Combine(work, "link"));
            Directory.Delete(Path.Combine(work, "circle"));
        }
    }

    [Fact]
    public async Task Unreadable_folders_are_skipped()
    {
        var work = Folder("work");
        var repo = await Temp.CreateAsync(@"work\repo");
        var locked = new DirectoryInfo(Folder(@"work\locked"));
        await Temp.CreateAsync(@"work\locked\inside");
        var rule = new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.ListDirectory, AccessControlType.Deny);
        var access = locked.GetAccessControl();
        access.AddAccessRule(rule);
        locked.SetAccessControl(access);
        try
        {
            Assert.Throws<UnauthorizedAccessException>(() => locked.GetDirectories());
            Assert.Equal([repo], await Repositories.FindRepositoriesAsync(work));
        }
        finally
        {
            access.RemoveAccessRule(rule);
            locked.SetAccessControl(access);
        }
    }

    [Fact]
    public async Task Can_be_cancelled_and_reports_a_missing_folder()
    {
        for (var i = 0; i < 5; i++) Folder($@"work\{i}\sub");
        using var cancellation = new CancellationTokenSource();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Repositories.FindRepositoriesAsync(Path.Combine(Temp.Root, "work"), new Callback(_ => cancellation.Cancel()), cancellation.Token));
        await FailsAsync(GitErrorKind.FolderNotFound, () => Repositories.FindRepositoriesAsync(Path.Combine(Temp.Root, "missing")));
    }

    private string Folder(string name) => Directory.CreateDirectory(Path.Combine(Temp.Root, name)).FullName;

    /// <summary>A junction needs no administrator rights, unlike a symbolic link.</summary>
    private static async Task LinkAsync(string link, string target)
    {
        using var process = Process.Start(new ProcessStartInfo("cmd", ["/c", "mklink", "/J", link, target]) { CreateNoWindow = true, RedirectStandardOutput = true })!;
        await process.WaitForExitAsync();
        Assert.True(Directory.Exists(link));
    }

    private sealed class Callback(Action<string> action) : IProgress<string>
    {
        public void Report(string value) => action(value);
    }
}
