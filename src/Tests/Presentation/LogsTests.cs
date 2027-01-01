using Microsoft.Extensions.DependencyInjection;
using VersionSidekick.Infrastructure.Dummy.Logs;
using VersionSidekick.Infrastructure.Logs;
using VersionSidekick.Presentation.Common;
using VersionSidekick.Presentation.Logs;
using VersionSidekick.Presentation.Shell;

namespace VersionSidekick.Tests.Presentation;

/// <summary>The Application logs document.</summary>
public sealed class LogsTests : IDisposable
{
    private static readonly DateTimeOffset Noon = new(DateTime.Today.AddHours(12));
    private readonly FakeDesktop _desktop = new();
    private readonly ServiceProvider _services;
    private readonly RepositorySession _session;

    public LogsTests()
    {
        _services = TestServices.Create(dummy: true, desktop: _desktop);
        _session = _services.GetRequiredService<RepositorySession>();
    }

    public void Dispose() => _services.Dispose();

    [Fact]
    public async Task Entries_are_filtered_by_period_and_severity()
    {
        var logs = Create(Entry("Old", LogLevel.Error, Noon.AddDays(-9)), Entry("Before", LogLevel.Error, Noon.AddDays(-1)),
            Entry("a", LogLevel.Information), Entry("b", LogLevel.Warning), Entry("c", LogLevel.Error), Entry("d", LogLevel.Error));
        Assert.Empty(logs.Entries);
        await logs.RefreshAsync();
        Assert.Equal(["Today", "Yesterday", "Last 7 days", "All days", DateOnly.FromDateTime(Noon.AddDays(-9).DateTime).ToString("D")], logs.Periods.Select(p => p.Title));
        Assert.Equal(("Today", "All", "12:00:00"), (logs.Period!.Title, logs.Filter.Title, logs.Entries[0].Time));
        Assert.Equal(["d", "c", "b", "a"], Operations(logs));

        string[][] expected = [["d", "c", "b", "a"], ["d", "c"], ["b"], ["a"]];
        foreach (var (filter, operations) in logs.Filters.Zip(expected))
        {
            filter.IsChosen = true;
            Assert.Equal(operations, Operations(logs));
            Assert.Equal(filter, Assert.Single(logs.Filters, f => f.IsChosen));
        }
        logs.Period = logs.Periods[1];
        Assert.Equal((0, "There are no entries of this severity in this period."), (logs.Entries.Count, logs.EmptyText));
        logs.Filters[0].IsChosen = true;
        Assert.Equal(["Before"], Operations(logs));
        Assert.Equal("", logs.EmptyText);

        // The period and the filter are kept.
        await logs.RefreshAsync();
        Assert.Equal(["Before"], Operations(logs));

        logs.Period = logs.Periods[2];
        Assert.Equal(["d", "c", "b", "a", "Before"], Operations(logs));
        Assert.Equal($"{Noon.AddDays(-1):yyyy-MM-dd} 12:00:00", logs.Entries[^1].Time);
        logs.Period = logs.Periods[3];
        Assert.Equal(["d", "c", "b", "a", "Before", "Old"], Operations(logs));
        logs.Period = logs.Periods[4];
        Assert.Equal(["Old"], Operations(logs));
    }

    [Fact]
    public async Task The_last_7_days_include_today()
    {
        var logs = Create([.. Enumerable.Range(0, 9).Reverse().Select(i => Entry($"{i}", LogLevel.Error, Noon.AddDays(-i)))]);
        await logs.RefreshAsync();
        logs.Period = logs.Periods[2];
        Assert.Equal(["0", "1", "2", "3", "4", "5", "6"], Operations(logs));
        Assert.Equal(4 + 7, logs.Periods.Count);
    }

    [Fact]
    public async Task Today_is_offered_even_without_entries()
    {
        var logs = Create(Entry("Before", LogLevel.Error, Noon.AddDays(-1)));
        await logs.RefreshAsync();
        Assert.Equal(("Today", 0, "There are no entries in this period."), (logs.Period!.Title, logs.Entries.Count, logs.EmptyText));
    }

    [Fact]
    public async Task Older_entries_continue_on_earlier_days()
    {
        var logs = Create([.. Enumerable.Range(0, 450).Select(i => Entry($"{i}", LogLevel.Error, Noon.AddDays((i / 150) - 2)))]);
        await logs.RefreshAsync();
        Assert.Equal((150, false), (logs.Entries.Count, logs.HasOlder));
        logs.Period = logs.Periods[3];
        Assert.Equal((200, "250", true), (logs.Entries.Count, Operations(logs)[^1], logs.HasOlder));
        await logs.ShowOlderCommand.ExecuteAsync(null);
        await logs.ShowOlderCommand.ExecuteAsync(null);
        Assert.Equal(Enumerable.Range(0, 450).Reverse().Select(i => $"{i}"), Operations(logs));
        Assert.False(logs.HasOlder);
    }

    [Fact]
    public async Task Older_entries_are_added_in_steps()
    {
        var log = new DummyAppLog(Enumerable.Range(0, 450).Select(i => Entry($"{i}", LogLevel.Error)));
        var logs = new LogsViewModel(_session, log);
        await logs.RefreshAsync();
        Assert.Equal((200, "449", "250", true), (logs.Entries.Count, Operations(logs)[0], Operations(logs)[^1], logs.HasOlder));
        logs.Selected = logs.Entries[10];
        var selected = logs.Selected;

        // A new entry meanwhile is shown with the next refresh, and none is shown twice.
        log.Write(LogLevel.Error, "New", "text");
        await logs.ShowOlderCommand.ExecuteAsync(null);
        Assert.Equal(Enumerable.Range(51, 399).Reverse().Select(i => $"{i}"), Operations(logs));
        Assert.Same(selected, logs.Selected);
        await logs.ShowOlderCommand.ExecuteAsync(null);
        Assert.Equal((450, "0", false), (logs.Entries.Count, Operations(logs)[^1], logs.HasOlder));

        await logs.RefreshAsync();
        Assert.Equal((200, "New", true), (logs.Entries.Count, Operations(logs)[0], logs.HasOlder));
        Assert.Equal("439", logs.Selected!.Operation);
    }

    [Fact]
    public async Task Exactly_one_step_has_no_older_entries()
    {
        var logs = Create([.. Enumerable.Range(0, LogsViewModel.Step).Select(i => Entry($"{i}", LogLevel.Error))]);
        await logs.RefreshAsync();
        Assert.Equal((LogsViewModel.Step, false), (logs.Entries.Count, logs.HasOlder));
    }

    [Fact]
    public async Task All_details_can_be_copied()
    {
        var time = new DateTimeOffset(DateTime.Today.AddHours(14), DateTimeOffset.Now.Offset).AddMilliseconds(81);
        var logs = Create(new LogEntry(time, LogLevel.Error, "git fetch", "System.FormatException", "One\nTwo", "   at A\n   at B", "0.1.0"), Entry("Start", LogLevel.Information));
        await logs.RefreshAsync();
        Assert.False(logs.CopyCommand.CanExecute(null));
        logs.Selected = logs.Entries[1];
        Assert.Equal(("14:00:00", "Error", "One Two"), (logs.Selected.Time, logs.Selected.Severity, logs.Selected.Message));
        logs.CopyCommand.Execute(null);
        Assert.Equal(
        [
            $"Time:       {time:yyyy-MM-dd} 14:00:00.081 {time:zzz}", "Severity:   Error", "Operation:  git fetch", "Exception:  System.FormatException", "Version:    0.1.0",
            "", "One", "Two", "", "   at A", "   at B",
        ], _desktop.Copied!.Split("\r\n"));
        logs.Selected = logs.Entries[0];
        Assert.EndsWith("Version:    0.1.0\r\n\r\ntext", logs.Selected.Details);
        Assert.DoesNotContain("Exception", logs.Selected.Details);
    }

    [Fact]
    public async Task Clearing_asks_first()
    {
        var logs = Create(Entry("a", LogLevel.Error));
        await logs.RefreshAsync();
        _desktop.Accept = false;
        await logs.ClearCommand.ExecuteAsync(null);
        Assert.Equal("Clear application logs", Assert.Single(_desktop.Asked));
        Assert.Equal(["a"], Operations(logs));

        _desktop.Accept = true;
        _session.Write("Stays");
        var output = _services.GetRequiredService<MainViewModel>().Output.Lines.Count;
        await logs.ClearCommand.ExecuteAsync(null);
        Assert.Equal((0, 4, "The log is empty.", "Application logs cleared"), (logs.Entries.Count, logs.Periods.Count, logs.EmptyText, _session.Notification));
        Assert.Equal(output, _services.GetRequiredService<MainViewModel>().Output.Lines.Count);
    }

    [Fact]
    public void Entries_are_read_only_while_the_document_is_shown()
    {
        var main = _services.GetRequiredService<MainViewModel>();
        Assert.Empty(main.Logs.Entries);
        main.ShowCommand.Execute(DocumentKind.Logs);
        main.Logs.Period = main.Logs.Periods.Single(p => p.Title == "All days");
        Assert.Equal(["Error", "Information", "Warning"], main.Logs.Entries.Select(e => e.Severity).Distinct().Order());
        main.Logs.Selected = main.Logs.Entries[0];
        main.ShowCommand.Execute(DocumentKind.Settings);
        Assert.Equal((0, null, false), (main.Logs.Entries.Count, main.Logs.Selected, main.Logs.HasOlder));
        main.Logs.OpenFolderCommand.Execute(null);
        Assert.Equal("Sample data has no log files.", _session.Notification);
    }

    [Fact]
    public async Task Files_that_cannot_be_used_are_explained()
    {
        var folder = Directory.CreateTempSubdirectory("version-sidekick-tests-").FullName;
        try
        {
            var log = new AppLog(Path.Combine(folder, "Logs"));
            var logs = new LogsViewModel(_session, log);
            await logs.RefreshAsync();
            Assert.Equal("The log is empty.", logs.EmptyText);
            logs.OpenFolderCommand.Execute(null);
            Assert.StartsWith("Location not found", _session.Notification);

            log.Write(LogLevel.Error, "a", "text");
            Assert.True(SpinWait.SpinUntil(() => log.GetDaysAsync().Result.Count == 1 && log.ReadAsync(log.GetDaysAsync().Result[0], null, 1).Result.Count == 1, TimeSpan.FromSeconds(20)));
            var file = Assert.Single(Directory.GetFiles(log.Folder));
            using (new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                await logs.RefreshAsync();
                Assert.StartsWith("The log could not be read.", logs.EmptyText);
                await logs.ClearCommand.ExecuteAsync(null);
                Assert.StartsWith("Some log files could not be deleted.", _session.Notification);
            }
            await logs.RefreshAsync();
            Assert.Equal(["a"], Operations(logs));

            // Leaving while it is being read.
            var reading = logs.RefreshAsync();
            logs.Release();
            await reading;
            Assert.Empty(logs.Entries);
            log.Close();
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }


    private static List<string> Operations(LogsViewModel logs) => [.. logs.Entries.Select(e => e.Operation)];

    private static LogEntry Entry(string operation, LogLevel level, DateTimeOffset? time = null) => new(time ?? Noon, level, operation, null, "text", null, "0.1.0");

    private LogsViewModel Create(params LogEntry[] entries) => new(_session, new DummyAppLog(entries));
}
