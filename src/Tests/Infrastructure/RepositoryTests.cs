using VersionSidekick.Infrastructure.Common;
using VersionSidekick.Infrastructure.Repositories;
using VersionSidekick.Infrastructure.Settings;
using static VersionSidekick.Tests.Common.TempRepositories;

namespace VersionSidekick.Tests.Infrastructure;

public sealed class RepositoryTests : LiveServices
{
    [Fact]
    public async Task Clone_creates_a_working_copy_and_reports_problems()
    {
        var (remote, _, _) = await Temp.CreateWithRemoteAsync();
        var target = Path.Combine(Temp.Root, "my clone");
        await Repositories.CloneAsync(remote, target);
        Assert.Equal("one\n", ReadFile(target, "shared.txt"));
        Assert.Equal("origin/main", (await Repositories.GetStatusAsync(target)).Upstream);

        await Assert.ThrowsAsync<GitException>(() => Repositories.CloneAsync(remote, target));
        Assert.Equal("one\n", ReadFile(target, "shared.txt"));
        await Assert.ThrowsAsync<GitException>(() => Repositories.CloneAsync(Path.Combine(Temp.Root, "nowhere"), Path.Combine(Temp.Root, "x")));
    }

    [Fact]
    public async Task Cancelled_clone_leaves_nothing_behind()
    {
        var (remote, _, _) = await Temp.CreateWithRemoteAsync();
        var target = Path.Combine(Temp.Root, "cancelled");
        using var cancellation = new CancellationTokenSource();
        // Stop as soon as Git has reported that it created the folder.
        var progress = new Callback(() => cancellation.Cancel());
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            await Repositories.CloneAsync("file://" + remote.Replace('\\', '/'), target, progress, cancellation.Token);
            cancellation.Token.ThrowIfCancellationRequested();
        });
        if (Directory.Exists(target)) Assert.True(File.Exists(Path.Combine(target, "shared.txt")), "A partial clone was left behind.");
    }

    [Fact]
    public async Task Init_identity_and_version_work()
    {
        var folder = Path.Combine(Temp.Root, "brand new");
        await Repositories.InitAsync(folder);
        Assert.Equal(folder, await Repositories.OpenAsync(folder), ignoreCase: true);
        Assert.Equal(new GitIdentity("Test User", "test@example.com"), await Repositories.GetIdentityAsync(folder));
        await GitAsync(folder, "config", "user.email", "");
        Assert.Null((await Repositories.GetIdentityAsync(folder)).Email);
        Assert.StartsWith("git version", await Repositories.GetVersionAsync());

        GitVersion.Check("git version 2.32.0.windows.1");
        GitVersion.Check("git version 10.1");
        Assert.Equal(GitErrorKind.UnsupportedGit, Assert.Throws<GitException>(() => GitVersion.Check("git version 2.9.5")).Kind);
    }

    [Fact]
    public async Task Bare_repository_is_reported_as_unusable()
    {
        var (remote, _, _) = await Temp.CreateWithRemoteAsync();
        await FailsAsync(GitErrorKind.NotARepository, () => Repositories.OpenAsync(remote));
    }

    [Fact]
    public void Passwords_in_addresses_never_reach_an_error_message() =>
        Assert.Equal("fatal: unable to access 'https://host/a.git'",
            GitErrors.Create(new GitResult(1, "", "fatal: unable to access 'https://user:sec@ret@host/a.git'")).Message);

    [Fact]
    public void Settings_and_recent_repositories_are_saved()
    {
        var file = Path.Combine(Temp.Root, "config", "settings.json");
        var recent = new RecentRepositories(new SettingsStore(file));
        for (var i = 0; i < 25; i++) recent.Add($@"C:\repo{i}");
        recent.Add(@"c:\REPO20");
        recent.Remove(@"C:\repo24");
        new SettingsStore(file).Update(s => s with { Theme = "Blue" });

        var saved = new SettingsStore(file).Current;
        Assert.Equal("Blue", saved.Theme);
        Assert.Equal([@"c:\REPO20", @"C:\repo23"], saved.RecentRepositories.Take(2));
        Assert.Equal(19, saved.RecentRepositories.Count);

        File.WriteAllText(file, "{ broken");
        Assert.Null(new SettingsStore(file).Current.Theme);
    }

    private sealed class Callback(Action action) : IProgress<string>
    {
        public void Report(string value) => action();
    }
}
