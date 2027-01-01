using System.Collections.ObjectModel;
using System.ComponentModel;

namespace VersionSidekick.Presentation.Shell;

/// <summary>The main window: documents, panels, pickers and reloading.</summary>
public partial class MainViewModel : ScreenViewModel
{
    private readonly IRepositoryService _repositoryService;

    public MainViewModel(RepositorySession session, IRepositoryService repositoryService, ExplorerViewModel explorer, ChangesViewModel changes,
        BranchesViewModel branches, SyncViewModel sync, HistoryViewModel history, WorkingTreeViewModel working, StashesViewModel stashes,
        RepositoriesViewModel repositories, WorktreesViewModel worktrees, SettingsViewModel settings, LogsViewModel logs, OutputViewModel output) : base(session)
    {
        _repositoryService = repositoryService;
        (Explorer, Changes, Branches, Output) = (explorer, changes, branches, output);
        (Sync, History, Working, Stashes, Repositories, Worktrees, Settings, Logs) = (sync, history, working, stashes, repositories, worktrees, settings, logs);
        Documents = [sync, history, working];
        ActiveDocument = sync;
        (ExplorerWidth, ChangesWidth) = (session.Settings.Current.ExplorerWidth, session.Settings.Current.ChangesWidth);
        session.ReloadAsync = ReloadAsync;
        session.Show = Show;
        session.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(RepositorySession.IsBusy) && session.IsBusy) ClosePickers();
        };
    }

    public ExplorerViewModel Explorer { get; }

    public ChangesViewModel Changes { get; }

    public BranchesViewModel Branches { get; }

    public OutputViewModel Output { get; }

    public SyncViewModel Sync { get; }

    public HistoryViewModel History { get; }

    public WorkingTreeViewModel Working { get; }

    public StashesViewModel Stashes { get; }

    public RepositoriesViewModel Repositories { get; }

    public WorktreesViewModel Worktrees { get; }

    public SettingsViewModel Settings { get; }

    public LogsViewModel Logs { get; }

    public ObservableCollection<DocumentViewModel> Documents { get; }

    [ObservableProperty] public partial double ExplorerWidth { get; set; }

    [ObservableProperty] public partial double ChangesWidth { get; set; }

    [ObservableProperty] public partial DocumentViewModel? ActiveDocument { get; set; }

    [ObservableProperty] public partial bool IsRepositoryPickerOpen { get; set; }

    [ObservableProperty] public partial bool IsBranchPickerOpen { get; set; }

    protected override IEnumerable<IRelayCommand> Commands => [RefreshCommand];

    /// <summary>Opens the repository of the given folder, or the most recent one.</summary>
    public async Task StartAsync(string? folder = null)
    {
        var path = folder ?? Repositories.Recent.FirstOrDefault()?.FullPath;
        if (path is null || !await Repositories.OpenAsync(path)) Show(DocumentKind.Repositories);
        _ = Repositories.RefreshUnreadAsync();
        if (Session.Settings.LoadProblem is { } problem)
        {
            Session.Write(problem, OutputKind.Warning);
            Session.Notify(problem);
        }
    }

    /// <summary>Remembers the panel sizes. Call when the app closes.</summary>
    public void SaveLayout() => Session.Settings.Update(s => s with { ExplorerWidth = ExplorerWidth, ChangesWidth = ChangesWidth, OutputHeight = Output.Height });

    public override async Task LoadAsync(RepositoryStatus status)
    {
        await Task.WhenAll(Changes.LoadAsync(status), Branches.LoadAsync(status), Sync.LoadAsync(status), History.LoadAsync(status),
            Stashes.LoadAsync(status), Repositories.LoadAsync(status), Worktrees.LoadAsync(status), Settings.LoadAsync(status));
        History.Review.SetUnpushed(Sync.Outgoing);
        await Explorer.LoadAsync(status);
    }

    [RelayCommand]
    private void Show(DocumentKind kind)
    {
        DocumentViewModel document = kind switch
        {
            DocumentKind.History => History,
            DocumentKind.Working => Working,
            DocumentKind.Repositories => Repositories,
            DocumentKind.Stashes => Stashes,
            DocumentKind.Settings => Settings,
            DocumentKind.Logs => Logs,
            _ => Sync,
        };
        if (kind is DocumentKind.Incoming or DocumentKind.Outgoing) Sync.IsIncoming = kind == DocumentKind.Incoming;
        if (!Documents.Contains(document)) Documents.Add(document);
        ActiveDocument = document;
    }

    [RelayCommand]
    private void ClosePickers()
    {
        IsRepositoryPickerOpen = false;
        IsBranchPickerOpen = false;
    }

    [RelayCommand]
    private void OpenBranchPicker() => IsBranchPickerOpen = IsReady;

    [RelayCommand]
    private void OpenRepositoryPicker() => IsRepositoryPickerOpen = !Session.IsBusy;

    [RelayCommand]
    private void About() => Session.Dialogs.ShowAbout();

    [RelayCommand]
    private void Close(DocumentViewModel document)
    {
        if (ActiveDocument == document) ActiveDocument = Sync;
        Documents.Remove(document);
    }

    /// <summary>Runs before the window closes. Asks first during an operation, because its result would never be seen.</summary>
    [RelayCommand]
    private void Closing(CancelEventArgs e) => e.Cancel = Session.IsBusy && !Session.Dialogs.Confirm("Close VersionSidekick",
        $"{Session.Command} is still running. If you close now, it may stop halfway, and you will not see whether it worked.", "Close anyway");

    /// <summary>Runs when the window becomes active, because files may have changed meanwhile.</summary>
    [RelayCommand]
    private Task ActivatedAsync() => Session.RefreshAsync();

    [RelayCommand(CanExecute = nameof(IsReady))]
    private Task RefreshAsync() => Session.RunAsync("git status", "Refreshed", _ => Task.CompletedTask);

    partial void OnActiveDocumentChanged(DocumentViewModel? value)
    {
        if (value is null) return;
        if (value != Working) Changes.ClearSelection();
        if (value == Repositories) _ = Repositories.RefreshShownAsync();
        if (value == Logs) _ = Logs.RefreshAsync();
        else Logs.Release();
        Explorer.SetDocument(value == History ? DocumentKind.History : value == Working ? DocumentKind.Working
            : value == Stashes ? DocumentKind.Stashes : value == Repositories ? DocumentKind.Repositories
            : value == Settings ? DocumentKind.Settings : value == Logs ? DocumentKind.Logs : DocumentKind.Incoming);
    }

    partial void OnIsBranchPickerOpenChanged(bool value)
    {
        if (value) Branches.Search = "";
    }

    partial void OnIsRepositoryPickerOpenChanged(bool value)
    {
        if (value) Repositories.Picker.Reset();
    }

    private async Task ReloadAsync()
    {
        var status = await _repositoryService.GetStatusAsync(Repository);
        Session.Status = status;
        await LoadAsync(status);
    }
}
