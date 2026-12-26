namespace MyGit.Presentation.Changes;

/// <summary>The Git Changes panel: stage, commit, discard and resolve conflicts.</summary>
public partial class ChangesViewModel(RepositorySession session, IChangeService changes, IHistoryService history, IConflictService conflicts, DiffSettings settings)
    : ScreenViewModel(session)
{
    private readonly HashSet<string> _collapsed = [];
    private IReadOnlyList<WorkingFileViewModel> _staged = [], _unstaged = [], _conflicted = [];
    private WorkingFileViewModel? _shown;
    private bool _loading;

    public DiffViewModel Diff { get; } = new(session, settings);

    /// <summary>Group headings and files in one list, so that long lists scroll smoothly.</summary>
    [ObservableProperty] public partial IReadOnlyList<object> Rows { get; private set; } = [];

    [ObservableProperty] public partial object? SelectedRow { get; set; }

    [ObservableProperty] public partial int Count { get; private set; }

    [ObservableProperty] public partial bool IsMerging { get; private set; }

    [ObservableProperty] public partial string SyncText { get; private set; } = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CommitCommand))]
    public partial string CommitMessage { get; set; } = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CommitCommand))]
    public partial bool Amend { get; set; }

    public IReadOnlyList<WorkingFileViewModel> Staged => _staged;

    public IReadOnlyList<WorkingFileViewModel> Unstaged => _unstaged;

    public IReadOnlyList<WorkingFileViewModel> Conflicted => _conflicted;

    protected override IEnumerable<IRelayCommand> Commands => [StageAllCommand, UnstageAllCommand, CommitCommand, AbortMergeCommand];

    private bool CanCommit => IsReady && !string.IsNullOrWhiteSpace(CommitMessage)
        && _conflicted.Count == 0 && (_staged.Count > 0 || Amend || IsMerging);

    public override Task LoadAsync(RepositoryStatus status)
    {
        _staged = Create(status.Staged, staged: true);
        _unstaged = Create(status.Unstaged, staged: false);
        _conflicted = Create(status.Conflicted, staged: false);
        Count = _staged.Count + _unstaged.Count + _conflicted.Count;
        IsMerging = status.MergeInProgress;
        SyncText = status.Upstream is null ? "Not published" : $"↓ {status.Behind} incoming · ↑ {status.Ahead} outgoing";
        CommitCommand.NotifyCanExecuteChanged();
        BuildRows();
        return Task.CompletedTask;
    }

    public async Task ToggleStageAsync(IReadOnlyList<FileChange> files, bool staged)
    {
        if (staged) await Session.RunAsync("git reset", "Unstaged", _ => changes.UnstageAsync(Repository, files));
        else await Session.RunAsync("git add", "Staged", _ => changes.StageAsync(Repository, files));
    }

    public async Task DiscardAsync(FileChange file)
    {
        if (Session.Dialogs.Confirm("Discard changes", $"Your changes to {file.Path} will be permanently lost.", "Discard"))
            await Session.RunAsync("git restore", "Changes discarded", _ => changes.DiscardAsync(Repository, [file]));
    }

    public async Task ResolveAsync(FileChange file, ConflictSide side) =>
        await Session.RunAsync($"git checkout --{side.ToString().ToLowerInvariant()}", $"Resolved using {side.ToString().ToLowerInvariant()}",
            _ => conflicts.ResolveConflictAsync(Repository, file, side));

    [RelayCommand(CanExecute = nameof(IsReady))]
    private Task StageAllAsync() => ToggleStageAsync([.. _unstaged.Select(f => f.Change)], staged: false);

    [RelayCommand(CanExecute = nameof(IsReady))]
    private Task UnstageAllAsync() => ToggleStageAsync([.. _staged.Select(f => f.Change)], staged: true);

    [RelayCommand(CanExecute = nameof(CanCommit))]
    private async Task CommitAsync()
    {
        if (!await Session.RunAsync(Amend ? "git commit --amend" : "git commit", "Committed", _ => changes.CommitAsync(Repository, CommitMessage, Amend))) return;
        CommitMessage = "";
        Amend = false;
    }

    [RelayCommand(CanExecute = nameof(IsReady))]
    private async Task AbortMergeAsync()
    {
        if (Session.Dialogs.Confirm("Abort merge", "The merge and any conflicts you have resolved will be undone.", "Abort merge"))
            await Session.RunAsync("git merge --abort", "Merge aborted", _ => conflicts.AbortMergeAsync(Repository));
    }

    /// <summary>Clears the selection, so that clicking the same file opens it again.</summary>
    public void ClearSelection() => SelectedRow = null;

    private void ToggleGroup(string title)
    {
        if (!_collapsed.Remove(title)) _collapsed.Add(title);
        BuildRows();
    }

    async partial void OnAmendChanged(bool value)
    {
        if (!value || CommitMessage.Length > 0 || !IsReady) return;
        try
        {
            if (await history.GetCommitsAsync(Repository, 0, 1) is [var last] && CommitMessage.Length == 0)
                CommitMessage = $"{last.Subject}\n\n{last.Body}".Trim();
        }
        catch (GitException ex)
        {
            Session.ShowError(ex);
        }
    }

    partial void OnSelectedRowChanged(object? value)
    {
        if (_loading || value is not WorkingFileViewModel file) return;
        ShowDiff(file);
        Session.Show(DocumentKind.Working);
    }

    private IReadOnlyList<WorkingFileViewModel> Create(IReadOnlyList<FileChange> files, bool staged) =>
        [.. files.Select(f => new WorkingFileViewModel(f, staged, Session, this))];

    private void BuildRows()
    {
        var selected = SelectedRow as WorkingFileViewModel;
        var shown = selected ?? _shown;
        List<object> rows = [];
        if (_conflicted.Count > 0) AddGroup("Conflicts", _conflicted, null, null);
        AddGroup("Staged changes", _staged, "Unstage all", UnstageAllCommand);
        AddGroup("Changes", _unstaged, "Stage all", StageAllCommand);

        // Keep the same file, or show the first one. This must not open the comparison by itself.
        _loading = true;
        Rows = rows;
        var files = rows.OfType<WorkingFileViewModel>().ToList();
        var file = files.Find(f => f.Path == shown?.Path && f.IsStaged == shown.IsStaged)
            ?? files.Find(f => f.Path == shown?.Path) ?? files.FirstOrDefault();
        SelectedRow = selected is null ? null : file;
        _loading = false;
        if (file is not null) ShowDiff(file);
        else Diff.Clear();

        void AddGroup(string title, IReadOnlyList<WorkingFileViewModel> group, string? action, IRelayCommand? command)
        {
            var collapsed = _collapsed.Contains(title);
            rows.Add(new ChangeGroupViewModel(title, group, collapsed, action, new RelayCommand(() => ToggleGroup(title)), command));
            if (!collapsed) rows.AddRange(group);
        }
    }

    private void ShowDiff(WorkingFileViewModel file)
    {
        _shown = file;
        _ = Diff.ShowFileAsync(file.Change, file.IsStaged ? "HEAD" : "Index", file.IsStaged ? "Index" : "Working tree",
            ct => changes.GetFileDiffAsync(Repository, file.Change, file.IsStaged, ct));
    }
}
