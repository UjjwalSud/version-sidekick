using System.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using VersionSidekick.Infrastructure.Dummy.Logs;
using VersionSidekick.Presentation.Common;
using VersionSidekick.Presentation.Output;
using VersionSidekick.Presentation.Shell;
using static VersionSidekick.Tests.Common.TempRepositories;

namespace VersionSidekick.Tests.Presentation;

/// <summary>Failures go to the application log once, and never leave the app unusable.</summary>
public sealed class ErrorRecordingTests : IDisposable
{
    private const string Unexpected = "Something went wrong. The details are in the application log.";
    private readonly TempRepositories _temp = new();
    private readonly FakeDesktop _desktop = new();
    private readonly ServiceProvider _services;
    private readonly MainViewModel _main;

    public ErrorRecordingTests()
    {
        _services = TestServices.Create(dummy: false, desktop: _desktop);
        _main = _services.GetRequiredService<MainViewModel>();
    }

    private IReadOnlyCollection<LogEntry> Entries => ((DummyAppLog)_services.GetRequiredService<IAppLog>()).Entries;

    public void Dispose()
    {
        _services.Dispose();
        _temp.Dispose();
    }

    [Fact]
    public async Task A_rejected_push_is_one_warning_and_git_output_stays_complete()
    {
        var (_, local, other) = await _temp.CreateWithRemoteAsync();
        await CommitFileAsync(other, "b.txt", "b", "Theirs");
        await GitAsync(other, "push");
        await CommitFileAsync(local, "a.txt", "a", "Mine");
        await _main.StartAsync(local);
        Assert.Empty(Entries);

        await _main.Sync.PushCommand.ExecuteAsync(null);
        var entry = Assert.Single(Entries);
        Assert.Equal((LogLevel.Warning, $"git push [{local}]", typeof(GitException).FullName), (entry.Level, entry.Operation, entry.ExceptionType));
        Assert.Contains(_main.Output.Lines, l => l.Text.Contains("[rejected]"));
        Assert.Equal("The remote has newer commits. Pull first, then push again.", _main.Session.Notification);
    }

    [Fact]
    public async Task Cancelling_is_not_recorded()
    {
        Assert.False(await _main.Session.RunAsync("git fetch", "Done", _ => throw new OperationCanceledException()));
        Assert.Equal("Cancelled", _main.Session.Notification);
        Assert.Empty(Entries);
    }

    [Fact]
    public async Task After_an_unexpected_error_the_next_operation_works()
    {
        await _main.StartAsync(await _temp.CreateAsync());
        Assert.False(await _main.Session.RunAsync("git fetch", "Done", _ => throw new InvalidOperationException("Details")));
        Assert.Equal((false, false, Unexpected), (_main.Session.IsBusy, _main.Session.CanCancel, _main.Session.Notification));
        var entry = Assert.Single(Entries);
        Assert.Equal((LogLevel.Error, "System.InvalidOperationException", "Details"), (entry.Level, entry.ExceptionType, entry.Message));
        Assert.NotNull(entry.StackTrace);
        Assert.DoesNotContain(_main.Output.Lines, l => l.Text.Contains("Details"));

        Assert.True(await _main.Session.RunAsync("git fetch", "Done", _ => Task.CompletedTask));
        Assert.Single(Entries);
    }

    [Fact]
    public async Task Without_a_usable_last_repository_the_list_is_shown()
    {
        var repo = await _temp.CreateAsync();
        var reload = _main.Session.ReloadAsync;
        _main.Session.ReloadAsync = () => throw new FormatException("Odd content");
        await _main.StartAsync(repo);
        Assert.Same(_main.Repositories, _main.ActiveDocument);
        Assert.False(_main.Session.IsBusy);
        Assert.Equal("System.FormatException", Assert.Single(Entries).ExceptionType);

        // Refreshing in the background fails in the same way, and recovers.
        await _main.ActivatedCommand.ExecuteAsync(null);
        Assert.Equal((2, Unexpected), (Entries.Count, _main.Session.Notification));
        _main.Session.ReloadAsync = reload;
        await _main.RefreshCommand.ExecuteAsync(null);
        Assert.Equal("main", _main.Session.BranchName);
    }

    [Fact]
    public async Task Publishing_from_a_folder_that_is_gone_is_explained()
    {
        var repo = await _temp.CreateAsync();
        await CommitFileAsync(repo, "a.txt", "a", "First");
        await _main.StartAsync(repo);
        // The lists still read the repository for a moment after it was opened.
        Assert.True(SpinWait.SpinUntil(TryMove, TimeSpan.FromSeconds(10)));
        await _main.Sync.PushCommand.ExecuteAsync(null);
        Assert.Equal("The folder was not found. It may have been moved, or its drive is not connected.", _main.Session.Notification);
        Assert.Equal($"Publish branch [{repo}]", Assert.Single(Entries).Operation);

        bool TryMove()
        {
            try
            {
                Directory.Move(repo, repo + "-moved");
                return true;
            }
            catch (IOException)
            {
                return false;
            }
        }
    }

    [Fact]
    public async Task A_repository_that_cannot_be_created_is_explained()
    {
        var file = Path.Combine(_temp.Root, "file");
        File.WriteAllText(file, "");
        _desktop.Folder = Path.Combine(file, "folder");
        await _main.Repositories.CreateCommand.ExecuteAsync(null);
        Assert.Contains("could not be created", _main.Session.Notification);
        Assert.Contains(_main.Output.Lines, l => l is { Kind: OutputKind.Error } && l.Text.Contains("could not be created"));
        Assert.Single(Entries);
    }

    [Fact]
    public async Task Closing_during_an_operation_asks_first()
    {
        Assert.False(IsStopped());
        Assert.Empty(_desktop.Asked);

        var end = new TaskCompletionSource();
        var operation = _main.Session.RunAsync("git push", "Push completed", _ => end.Task);
        _desktop.Accept = false;
        Assert.True(IsStopped());
        Assert.Equal("git push is still running. If you close now, it may stop halfway, and you will not see whether it worked.", _desktop.Message);
        _desktop.Accept = true;
        Assert.False(IsStopped());
        Assert.Equal(2, _desktop.Asked.Count);

        end.SetResult();
        await operation;
        Assert.False(IsStopped());
        Assert.Equal(2, _desktop.Asked.Count);

        bool IsStopped()
        {
            var closing = new CancelEventArgs();
            _main.ClosingCommand.Execute(closing);
            return closing.Cancel;
        }
    }

    [Fact]
    public void Damaged_settings_are_recorded_without_their_content()
    {
        var file = Path.Combine(_temp.Root, "settings.json");
        File.WriteAllText(file, "{ \"Secret\": tr");
        using var services = TestServices.Create(dummy: false, settingsFile: file);
        _ = services.GetRequiredService<MainViewModel>();
        var entry = Assert.Single(((DummyAppLog)services.GetRequiredService<IAppLog>()).Entries);
        Assert.Equal((LogLevel.Warning, "The settings file was damaged, and was kept as settings.json.bad."), (entry.Level, entry.Message));
    }
}
