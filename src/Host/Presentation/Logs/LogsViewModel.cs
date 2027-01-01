using System.Collections.ObjectModel;

namespace VersionSidekick.Presentation.Logs;

/// <summary>The Application logs document. It reads the log only while it is shown.</summary>
public partial class LogsViewModel : DocumentViewModel
{
    /// <summary>How many entries are read at first, and added by each "Show older".</summary>
    public const int Step = 200;

    private readonly IAppLog _log;
    private CancellationTokenSource _reading = new();
    private bool _isChangingPeriods;

    /// <summary>The days that have entries, the newest first.</summary>
    private IReadOnlyList<DateOnly> _days = [];

    public LogsViewModel(RepositorySession session, IAppLog log) : base(session, "Application logs", "log", canClose: true)
    {
        _log = log;
        Filters =
        [
            new LogFilterViewModel("All", null, this), new LogFilterViewModel("Errors", LogLevel.Error, this),
            new LogFilterViewModel("Warnings", LogLevel.Warning, this), new LogFilterViewModel("Information", LogLevel.Information, this),
        ];
        Filter = Filters[0];
    }

    public IReadOnlyList<LogFilterViewModel> Filters { get; }

    [ObservableProperty] public partial LogFilterViewModel Filter { get; set; }

    [ObservableProperty] public partial IReadOnlyList<LogPeriodViewModel> Periods { get; private set; } = [];

    [ObservableProperty] public partial LogPeriodViewModel? Period { get; set; }

    /// <summary>The newest first. Always the same list, because the window keeps a replaced one in memory for a while.</summary>
    public ObservableCollection<LogEntryViewModel> Entries { get; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CopyCommand))]
    public partial LogEntryViewModel? Selected { get; set; }

    [ObservableProperty] public partial bool HasOlder { get; private set; }

    /// <summary>Shown instead of an empty list.</summary>
    [ObservableProperty] public partial string EmptyText { get; private set; } = "";

    /// <summary>The log does not depend on the open repository.</summary>
    public override Task LoadAsync(RepositoryStatus status) => Task.CompletedTask;

    /// <summary>Reads the chosen period again, or today. Call when the document is shown.</summary>
    [RelayCommand]
    public Task RefreshAsync() => ReadAsync(async ct =>
    {
        var days = await _log.GetDaysAsync(ct);
        ct.ThrowIfCancellationRequested();
        var chosen = Period?.Title;
        _isChangingPeriods = true;
        Periods = LogPeriodViewModel.Create(DateOnly.FromDateTime(DateTime.Now), days);
        Period = Periods.FirstOrDefault(p => p.Title == chosen) ?? Periods[0];
        _isChangingPeriods = false;
        await ReadPeriodAsync(ct);
    });

    /// <summary>Frees the memory. Call when another document is shown.</summary>
    public void Release()
    {
        _reading.Cancel();
        Entries.Clear();
        (Selected, HasOlder, EmptyText) = (null, false, "");
    }

    [RelayCommand]
    private Task ShowOlderAsync() => ReadAsync(async ct =>
    {
        if (Period is null || Entries.Count == 0) return;
        var (read, hasOlder) = await ReadEntriesAsync(Period, Entries.Count + Step, ct);
        // New entries may have come in at the other end meanwhile. If the last one is gone, the log was cleared.
        var known = read.ToList().LastIndexOf(Entries[^1].Entry) + 1;
        if (known == 0) Entries.Clear();
        Add(read.Skip(known), hasOlder);
    });

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void Copy()
    {
        Session.Shell.CopyText(Selected!.Details);
        Session.Notify("Details copied");
    }

    private bool HasSelection => Selected is not null;

    [RelayCommand]
    private void OpenFolder()
    {
        if (_log.Folder is null) Session.Notify("Sample data has no log files.");
        else if (!Session.Shell.OpenInExplorer(_log.Folder)) Session.Notify($"Location not found: {_log.Folder}");
    }

    [RelayCommand]
    private async Task ClearAsync()
    {
        if (!Session.Dialogs.Confirm("Clear application logs",
            "All application logs will be permanently deleted. Git Output and your repositories are not affected.", "Clear")) return;
        Session.Notify(await _log.ClearAsync() ? "Application logs cleared"
            : "Some log files could not be deleted. Close other programs that use them, then try again.");
        await RefreshAsync();
    }

    partial void OnFilterChanged(LogFilterViewModel value)
    {
        foreach (var filter in Filters) filter.Refresh();
        if (Period is not null) _ = ReadAsync(ReadPeriodAsync);
    }

    partial void OnPeriodChanged(LogPeriodViewModel? value)
    {
        if (!_isChangingPeriods) _ = ReadAsync(ReadPeriodAsync);
    }

    private async Task ReadPeriodAsync(CancellationToken ct)
    {
        var selected = Selected?.Entry;
        var (read, hasOlder) = Period is null ? ([], false) : await ReadEntriesAsync(Period, Step, ct);
        Entries.Clear();
        Add(read, hasOlder);
        Selected = Entries.FirstOrDefault(e => e.Entry == selected);
    }

    private void Add(IEnumerable<LogEntry> entries, bool hasOlder)
    {
        foreach (var entry in entries) Entries.Add(new LogEntryViewModel(entry, Period?.HasSeveralDays == true));
        HasOlder = hasOlder;
        EmptyText = Entries.Count > 0 ? "" : _days.Count == 0 ? "The log is empty."
            : Filter.Level is null ? "There are no entries in this period." : "There are no entries of this severity in this period.";
    }

    private async Task<(IReadOnlyList<LogEntry> Entries, bool HasOlder)> ReadEntriesAsync(LogPeriodViewModel period, int count, CancellationToken ct)
    {
        _days = await _log.GetDaysAsync(ct);
        List<LogEntry> read = [];
        foreach (var day in _days.Where(d => d >= period.From && d <= period.To))
        {
            // One more than needed tells whether there are older ones. Earlier days are not read before they are needed.
            read.AddRange(await _log.ReadAsync(day, Filter.Level, count + 1 - read.Count, ct));
            if (read.Count > count) break;
        }
        ct.ThrowIfCancellationRequested();
        return ([.. read.Take(count)], read.Count > count);
    }

    /// <summary>Only the last of several quick choices is shown.</summary>
    private async Task ReadAsync(Func<CancellationToken, Task> read)
    {
        _reading.Cancel();
        var reading = _reading = new CancellationTokenSource();
        try
        {
            await read(reading.Token);
        }
        catch (OperationCanceledException)
        {
            // Another choice was made, or the document was left.
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            if (reading.IsCancellationRequested) return;
            Release();
            EmptyText = "The log could not be read. Another program may be using the file. Close it, then refresh.";
        }
    }
}
