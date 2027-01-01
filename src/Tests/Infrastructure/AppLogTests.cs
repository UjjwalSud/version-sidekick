using System.Diagnostics;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.Json;
using VersionSidekick.Infrastructure.Logs;

namespace VersionSidekick.Tests.Infrastructure;

/// <summary>The application log must be complete, and must never disturb the app.</summary>
public sealed class AppLogTests : IDisposable
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);
    private readonly string _root = Directory.CreateTempSubdirectory("version-sidekick-tests-").FullName;
    private readonly TestClock _clock = new(new DateTimeOffset(2027, 1, 1, 14, 3, 22, 481, TimeSpan.FromHours(5.5)));

    private string Logs => Path.Combine(_root, "Logs");

    private string Today => Path.Combine(Logs, "2027-01-01.jsonl");

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void An_entry_has_every_field_on_one_line()
    {
        var log = new AppLog(Logs, _clock);
        log.Write(LogLevel.Error, @"Open D:\Samples\shop-api", Throw(new FormatException("First line\nSecond line", new IOException("Inside"))));
        log.Write(LogLevel.Information, "Start", "Größe +1");
        log.Close();

        var lines = ReadLines(Today, 2);
        using var entry = JsonDocument.Parse(lines[0]);
        var fields = entry.RootElement;
        Assert.Equal(["time", "level", "operation", "exceptionType", "message", "stackTrace", "version"], fields.EnumerateObject().Select(f => f.Name));
        Assert.Equal(_clock.Now, fields.GetProperty("time").GetDateTimeOffset());
        Assert.Contains("+05:30", lines[0]);
        Assert.Equal(("Error", @"Open D:\Samples\shop-api", "System.FormatException"), (Text("level"), Text("operation"), Text("exceptionType")));
        Assert.Equal("First line\nSecond line\n---> System.IO.IOException: Inside", Text("message"));
        Assert.Contains($"{nameof(AppLogTests)}.{nameof(Throw)}", Text("stackTrace"));
        Assert.Matches(@"^\d+\.\d+\.\d+$", Text("version"));
        Assert.Contains("Größe +1", lines[1]);
        Assert.Contains("\"exceptionType\":null", lines[1]);

        string? Text(string name) => fields.GetProperty(name).GetString();
    }

    [Fact]
    public void Earlier_entries_are_never_changed()
    {
        Directory.CreateDirectory(Logs);
        File.WriteAllText(Today, "earlier\n");
        var log = new AppLog(Logs, _clock);
        log.Write(LogLevel.Warning, "Next", "text");
        log.Close();
        Assert.Equal("earlier", ReadLines(Today, 2)[0]);
    }

    [Fact]
    public async Task Nothing_is_lost_or_mixed_up_by_several_threads_and_windows()
    {
        AppLog[] windows = [new(Logs, _clock), new(Logs, _clock)];
        await Task.WhenAll(Enumerable.Range(0, 8).Select(t => Task.Run(() =>
        {
            for (var i = 0; i < 200; i++) windows[t % 2].Write(LogLevel.Error, $"{t}-{i}", "text");
        })));
        foreach (var window in windows) window.Close();

        var operations = ReadLines(Today, 1_600).Select(l => JsonDocument.Parse(l).RootElement.GetProperty("operation").GetString());
        Assert.Equal(1_600, operations.Distinct().Count());
    }

    [Fact]
    public void A_new_day_starts_a_new_file()
    {
        // Midnight where the user is, not in UTC.
        _clock.Now = new DateTimeOffset(2027, 1, 1, 23, 59, 59, TimeSpan.FromHours(5.5));
        var log = new AppLog(Logs, _clock);
        log.Write(LogLevel.Error, "Before", "text");
        _clock.Now += TimeSpan.FromSeconds(2);
        log.Write(LogLevel.Error, "After", "text");
        log.Close();
        Assert.Contains("Before", Assert.Single(ReadLines(Today, 1)));
        Assert.Contains("After", Assert.Single(ReadLines(Path.Combine(Logs, "2027-01-02.jsonl"), 1)));
    }

    [Fact]
    public void Only_log_files_older_than_30_days_are_removed()
    {
        string[] kept = ["2026-12-02.jsonl", "2028-01-01.jsonl", "2020-01-01.txt", "2020-01-01-copy.jsonl", "notes.jsonl", "settings.json"];
        Directory.CreateDirectory(Path.Combine(Logs, "2020-01-01.jsonl.d"));
        foreach (var name in kept.Concat(["2026-12-01.jsonl", "2020-02-29.jsonl"])) File.WriteAllText(Path.Combine(Logs, name), "");

        var log = new AppLog(Logs, _clock);
        Assert.True(SpinWait.SpinUntil(() => Names().Length == kept.Length, Patience));
        Assert.Equal(kept.Order(), Names());

        // The next day, while the app is still open.
        _clock.Now += TimeSpan.FromDays(1);
        log.Write(LogLevel.Information, "Next day", "text");
        log.Close();
        ReadLines(Path.Combine(Logs, "2027-01-02.jsonl"), 1);
        Assert.True(SpinWait.SpinUntil(() => !Names().Contains("2026-12-02.jsonl"), Patience));
        Assert.Equal(kept.Skip(1).Append("2027-01-02.jsonl").Order(), Names());

        string[] Names() => [.. Directory.GetFiles(Logs).Select(f => Path.GetFileName(f)!).Order()];
    }

    [Fact]
    public void The_same_error_is_recorded_once()
    {
        var log = new AppLog(Logs, _clock);
        var error = Throw(new InvalidOperationException("one"));
        log.Write(LogLevel.Error, "First place", error);
        log.Write(LogLevel.Error, "Second place", error);
        log.Write(LogLevel.Error, "Background task", new AggregateException(error));

        // Another exception with the same text, as from a timer that keeps failing.
        log.Write(LogLevel.Error, "First place", Throw(new InvalidOperationException("one")));
        _clock.Now += TimeSpan.FromSeconds(59);
        log.Write(LogLevel.Error, "First place", Throw(new InvalidOperationException("one")));
        log.Write(LogLevel.Error, "First place", Throw(new InvalidOperationException("two")));
        _clock.Now += TimeSpan.FromSeconds(1);
        log.Write(LogLevel.Error, "First place", Throw(new InvalidOperationException("one")));
        log.Close();

        var messages = ReadLines(Today, 3).Select(l => JsonDocument.Parse(l).RootElement.GetProperty("message").GetString());
        Assert.Equal(["one", "two", "one"], messages);
    }

    [Fact]
    public void A_file_in_use_delays_neither_the_app_nor_later_entries()
    {
        Directory.CreateDirectory(Logs);
        var log = new AppLog(Logs, _clock);
        using (new FileStream(Today, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            var time = Stopwatch.StartNew();
            for (var i = 0; i < 5_000; i++) log.Write(LogLevel.Error, $"{i}", "text");
            log.Close();
            Assert.InRange(time.Elapsed, TimeSpan.Zero, TimeSpan.FromSeconds(5));
        }
        var next = new AppLog(Logs, _clock);
        next.Write(LogLevel.Error, "Next", "text");
        next.Close();
        Assert.True(SpinWait.SpinUntil(() => ReadLines(Today, 1).Any(l => l.Contains("Next")), Patience));
    }

    [Fact]
    public void A_folder_that_cannot_be_written_to_is_tried_again()
    {
        var folder = Directory.CreateDirectory(Logs);
        var rule = new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.CreateFiles, AccessControlType.Deny);
        var access = folder.GetAccessControl();
        access.AddAccessRule(rule);
        folder.SetAccessControl(access);
        var log = new AppLog(Logs, _clock);
        try
        {
            log.Write(LogLevel.Error, "Refused", "text");
            Thread.Sleep(200);
            Assert.Empty(Directory.GetFiles(Logs));
        }
        finally
        {
            access.RemoveAccessRule(rule);
            folder.SetAccessControl(access);
        }
        log.Write(LogLevel.Error, "Accepted", "text");
        log.Close();
        log.Write(LogLevel.Error, "After closing", "text");
        Assert.Contains("Accepted", ReadLines(Today, 1)[^1]);
    }

    [Fact]
    public void A_folder_that_cannot_exist_causes_no_error()
    {
        File.WriteAllText(Logs, "This is a file.");
        var log = new AppLog(Logs, _clock);
        log.Write(LogLevel.Error, "Lost", "text");
        log.Close();
        Assert.Equal("This is a file.", File.ReadAllText(Logs));
    }

    private static Exception Throw(Exception error)
    {
        try
        {
            throw error;
        }
        catch (Exception ex)
        {
            return ex;
        }
    }

    /// <summary>Waits for that many lines, because closing waits only a moment and the computer may be busy.</summary>
    private static string[] ReadLines(string file, int count)
    {
        string[] lines = [];
        Assert.True(SpinWait.SpinUntil(() => File.Exists(file) && (lines = Read()).Length >= count, Patience), $"Found {lines.Length} of {count} lines.");
        return lines;

        string[] Read()
        {
            using var reader = new StreamReader(new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
            return reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries);
        }
    }
}
