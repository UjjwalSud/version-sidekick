namespace VersionSidekick.Presentation.Common;

/// <summary>
/// The open repository and the operation in progress, shared by all screens.
/// Runs one operation at a time and reloads the screens afterwards.
/// </summary>
public partial class RepositorySession(IDialogService dialogs, IShellService shell, ISettingsStore settings, OutputViewModel output, IAppLog log) : ObservableObject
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

    /// <summary>The operation that runs now, or that ran last.</summary>
    public string Command { get; private set; } = "";

    public string RepositoryName => Repository is null ? "No repository" : Path.GetFileName(Repository);

    public string BranchName => Status is null ? "No branch" : Status.Branch ?? "Detached HEAD";

    public bool IsReady => !IsBusy && Repository is not null;

    /// <summary>Reloads every screen. Set by the shell.</summary>
    public Func<Task> ReloadAsync { get; set; } = () => Task.CompletedTask;

    /// <summary>Asks the shell to show a document. Set by the shell.</summary>
    public Action<DocumentKind> Show { get; set; } = _ => { };

    /// <summary>
    /// Runs an operation, then reloads, because even a failed operation can change the repository.
    /// Returns true if it succeeded. Does nothing while another operation is running. Whatever fails, the session is ready again afterwards.
    /// </summary>
    public Task<bool> RunAsync(string command, string doneMessage, Func<CancellationToken, Task> operation, bool canCancel = false) =>
        RunAsync(command, () => new OperationResult(doneMessage), operation, canCancel);

    /// <summary>The same, for operations whose message depends on what happened.</summary>
    public async Task<bool> RunAsync(string command, Func<OperationResult> doneMessage, Func<CancellationToken, Task> operation, bool canCancel = false)
    {
        if (IsBusy) return false;

        using var cancellation = new CancellationTokenSource();
        try
        {
            (_operation, Command) = (cancellation, command);
            IsBusy = true;
            CanCancel = canCancel;
            Message = $"{command}...";
            output.Write(command);
            var succeeded = false;
            OperationResult result;
            try
            {
                await _refresh;
                await operation(cancellation.Token);
                result = doneMessage();
                succeeded = true;
            }
            catch (OperationCanceledException)
            {
                result = new("Cancelled", OutputKind.Warning);
            }
            catch (Exception ex)
            {
                result = Fail(ex);
            }

            CanCancel = false;
            _operation = null;
            try
            {
                if (Repository is not null) await ReloadAsync();
            }
            catch (Exception ex)
            {
                result = Fail(ex);
                succeeded = false;
            }
            IsBusy = false;
            Message = succeeded ? "Ready" : result.Text;
            output.Write(result.Text, result.Kind);
            output.EndGroup();
            Notify(result.Text);
            return succeeded;
        }
        finally
        {
            (_operation, CanCancel, IsBusy) = (null, false, false);
        }

        OperationResult Fail(Exception ex)
        {
            Record(command, ex);
            if (ex is not GitException git) return new(ErrorText.For(ex), OutputKind.Error);
            output.Write(git.Message, ErrorText.KindOf(git));
            return new(ErrorText.For(git), ErrorText.KindOf(git));
        }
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

    /// <summary>Adds text to the output panel. During an operation it belongs to that operation.</summary>
    public void Write(string text, OutputKind kind = OutputKind.Normal)
    {
        output.Write(text, kind);
        if (!IsBusy) output.EndGroup();
    }

    /// <summary>Tells the user about a failure outside an operation, and records it.</summary>
    /// <param name="operation">What the app was doing, for the application log.</param>
    public void ShowError(string operation, Exception error)
    {
        Record(operation, error);
        if (error is GitException git) Write(git.Message, ErrorText.KindOf(git));
        Notify(ErrorText.For(error));
    }

    /// <summary>Adds a failure to the application log, with the open repository. Git Output is for the user, and is written separately.</summary>
    public void Record(string operation, Exception error) =>
        log.Write(ErrorText.LevelOf(error), Repository is null ? operation : $"{operation} [{Repository}]", error);

    /// <summary>Tells the user what to do first, instead of running an operation that cannot work.</summary>
    public void Warn(string text)
    {
        Write(text, OutputKind.Warning);
        Notify(text);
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
            Record("Refresh", ex);
            Write(ex.Message, ErrorText.KindOf(ex));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            ShowError("Refresh", ex);
        }
    }

    // Progress arrives through the UI queue, so late updates must not replace the final message.
    public IProgress<string> CreateProgress(string prefix = "") => new Progress<string>(text => { if (IsBusy) Message = prefix + text; });

    public PathViewModel CreatePath(string relativePath) =>
        new(Path.Combine(Repository ?? "", relativePath.Replace('/', '\\')), this, isFile: true);
}
