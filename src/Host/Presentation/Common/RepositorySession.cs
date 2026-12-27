namespace VersionSidekick.Presentation.Common;

/// <summary>
/// The open repository and the operation in progress, shared by all screens.
/// Runs one operation at a time and reloads the screens afterwards.
/// </summary>
public partial class RepositorySession(IDialogService dialogs, IShellService shell, ISettingsStore settings, OutputViewModel output) : ObservableObject
{
    private static readonly TimeSpan NotificationTime = TimeSpan.FromSeconds(3);
    private CancellationTokenSource? _operation;
    private readonly Dictionary<string, DateTime> _fetched = new(StringComparer.OrdinalIgnoreCase);
    private int _notifications;
    private Task _refresh = Task.CompletedTask;

    public IDialogService Dialogs { get; } = dialogs;

    public IShellService Shell { get; } = shell;

    public ISettingsStore Settings { get; } = settings;

    /// <summary>Root path of the open repository, or null.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RepositoryName))]
    public partial string? Repository { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BranchName))]
    public partial RepositoryStatus? Status { get; set; }

    /// <summary>Shown in the status bar.</summary>
    [ObservableProperty]
    public partial string Message { get; private set; } = "Ready";

    /// <summary>Shown briefly in the corner of the window; empty when hidden.</summary>
    [ObservableProperty]
    public partial string Notification { get; private set; } = "";

    [ObservableProperty]
    public partial bool IsBusy { get; private set; }

    /// <summary>True only during network operations; stopping a local write midway could leave a lock file behind.</summary>
    [ObservableProperty]
    public partial bool CanCancel { get; private set; }

    public string RepositoryName => Repository is null ? "No repository" : Path.GetFileName(Repository);

    public string BranchName => Status is null ? "No branch" : Status.Branch ?? "Detached HEAD";

    public bool IsReady => !IsBusy && Repository is not null;

    /// <summary>Reloads every screen. Set by the shell.</summary>
    public Func<Task> ReloadAsync { get; set; } = () => Task.CompletedTask;

    /// <summary>Asks the shell to show a document. Set by the shell.</summary>
    public Action<DocumentKind> Show { get; set; } = _ => { };

    /// <summary>
    /// Runs an operation, then reloads, because even a failed operation can change the repository.
    /// Returns true if it succeeded. Does nothing while another operation is running.
    /// </summary>
    public Task<bool> RunAsync(string command, string doneMessage, Func<CancellationToken, Task> operation, bool canCancel = false) =>
        RunAsync(command, () => doneMessage, operation, canCancel);

    /// <summary>The same, for operations whose message depends on what happened.</summary>
    public async Task<bool> RunAsync(string command, Func<string> doneMessage, Func<CancellationToken, Task> operation, bool canCancel = false)
    {
        if (IsBusy) return false;

        using var cancellation = new CancellationTokenSource();
        _operation = cancellation;
        IsBusy = true;
        CanCancel = canCancel;
        Message = $"{command}...";
        output.Write(command);
        var succeeded = false;
        string result;
        try
        {
            await _refresh;
            await operation(cancellation.Token);
            result = doneMessage();
            succeeded = true;
        }
        catch (OperationCanceledException)
        {
            result = "Cancelled";
        }
        catch (GitException ex)
        {
            output.Write(ex.Message);
            result = ErrorText.For(ex);
        }

        CanCancel = false;
        _operation = null;
        try
        {
            if (Repository is not null) await ReloadAsync();
        }
        catch (GitException ex)
        {
            output.Write(ex.Message);
            result = ErrorText.For(ex);
            succeeded = false;
        }
        IsBusy = false;
        Message = succeeded ? "Ready" : result;
        output.Write(result);
        Notify(result);
        return succeeded;
    }

    /// <summary>Picks up changes made outside VersionSidekick, without messages. Skipped while an operation is running, because that reloads anyway.</summary>
    public Task RefreshAsync()
    {
        if (IsReady && _refresh.IsCompleted) _refresh = RefreshCoreAsync();
        return _refresh;
    }

    public void Cancel() => _operation?.Cancel();

    /// <summary>When a repository was last fetched in this session, or null.</summary>
    public DateTime? GetFetchTime(string repository) => _fetched.TryGetValue(repository, out var time) ? time : null;

    public void SetFetched(string repository) => _fetched[repository] = DateTime.Now;

    /// <summary>Adds a line to the output panel.</summary>
    public void Write(string text) => output.Write(text);

    public void ShowError(GitException error)
    {
        output.Write(error.Message);
        Notify(ErrorText.For(error));
    }

    public async void Notify(string text)
    {
        var id = ++_notifications;
        Notification = text;
        await Task.Delay(NotificationTime);
        if (id == _notifications) Notification = "";
    }

    private async Task RefreshCoreAsync()
    {
        try
        {
            await ReloadAsync();
        }
        catch (GitException ex)
        {
            output.Write(ex.Message);
        }
    }

    // Progress arrives through the UI queue, so late updates must not replace the final message.
    public IProgress<string> CreateProgress(string prefix = "") => new Progress<string>(text => { if (IsBusy) Message = prefix + text; });

    public PathViewModel CreatePath(string relativePath) =>
        new(Path.Combine(Repository ?? "", relativePath.Replace('/', '\\')), this, isFile: true);
}
