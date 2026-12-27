namespace VersionSidekick.Presentation.Changes;

/// <summary>The Git Changes panel: stage, commit, discard and resolve conflicts.</summary>
public partial class ChangesViewModel(RepositorySession session, IChangeService changes, IHistoryService history, IConflictService conflicts, DiffSettings settings)
    : ScreenViewModel(session)
{
    private readonly HashSet<string> _collapsed = [];
    private readonly Dictionary<string, (string Message, bool Amend)> _drafts = new(StringComparer.OrdinalIgnoreCase);
    private IReadOnlyList<WorkingFileViewModel> _staged = [], _unstaged = [], _conflicted = [];
    private string? _repository;
    private WorkingFileViewModel? _shown;
    private bool _loading;

    public DiffViewModel Diff { get; } = new(session, settings);

    /// <summary>Group headings and files in one list, so that long lists scroll smoothly.</summary>
    [ObservableProperty] public partial IReadOnlyList<object> Rows { get; private set; } = [];

    [ObservableProperty] public partial object? SelectedRow { get; set; }

    [ObservableProperty] public partial int Count { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPaused), nameof(OperationText), nameof(AbortText), nameof(CanBeContinued))]
    public partial PausedOperation Operation { get; private set; }

    public bool IsPaused => Operation != PausedOperation.None;

    /// <summary>A merge is completed by committing instead.</summary>
    public bool CanBeContinued => Operation is not (PausedOperation.None or PausedOperation.Merge);

    public string OperationText => $"{OperationName} in progress";

    public string AbortText => $"Abort {OperationName.ToLowerInvariant()}";

    private string CommandName => OperationName.ToLowerInvariant();

    private string OperationName => Operation == PausedOperation.CherryPick ? "Cherry-pick" : Operation.ToString();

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

    protected override IEnumerable<IRelayCommand> Commands => [StageAllCommand, UnstageAllCommand, CommitCommand, ContinueCommand, AbortCommand];

    private bool CanCommit => IsReady && _repository == Repository && !string.IsNullOrWhiteSpace(CommitMessage)
        && _conflicted.Count == 0 && (_staged.Count > 0 || Amend || Operation == PausedOperation.Merge);

    private bool CanContinue => IsReady && CanBeContinued && _conflicted.Count == 0;

    public override Task LoadAsync(RepositoryStatus status)
    {
        // A refresh that finds nothing new must not disturb the list.
        var isSame = _repository == Repository && Operation == status.Operation && status.Staged.SequenceEqual(_staged.Select(f => f.Change))
            && status.Unstaged.SequenceEqual(_unstaged.Select(f => f.Change)) && status.Conflicted.SequenceEqual(_conflicted.Select(f => f.Change));
        if (_repository != Repository) SwitchDraft();
        Operation = status.Operation;
        SyncText = status.Upstream is null ? "Not published" : $"↓ {status.Behind} incoming · ↑ {status.Ahead} outgoing";
        if (isSame && _shown is not null)
        {
            ShowDiff(_shown);
            return Task.CompletedTask;
        }
        _staged = Create(status.Staged, staged: true);
        _unstaged = Create(status.Unstaged, staged: false);
        _conflicted = Create(status.Conflicted, staged: false);
        Count = _staged.Count + _unstaged.Count + _conflicted.Count;
        CommitCommand.NotifyCanExecuteChanged();
        ContinueCommand.NotifyCanExecuteChanged();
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

    [RelayCommand(CanExecute = nameof(CanContinue))]
    private Task ContinueAsync() =>
        Session.RunAsync($"git {CommandName} --continue", $"{OperationName} completed", _ => conflicts.ContinueAsync(Repository, Operation));

    [RelayCommand(CanExecute = nameof(IsReady))]
    private async Task AbortAsync()
    {
        if (Session.Dialogs.Confirm(AbortText, $"The {OperationName.ToLowerInvariant()} and any conflicts you have resolved will be undone.", AbortText))
            await Session.RunAsync($"git {CommandName} --abort", $"{OperationName} aborted", _ => conflicts.AbortAsync(Repository, Operation));
    }

    /// <summary>Clears the selection, so that clicking the same file opens it again.</summary>
    public void ClearSelection() => SelectedRow = null;

    private void ToggleGroup(string title)
    {
        if (!_collapsed.Remove(title)) _collapsed.Add(title);
        BuildRows();
    }

    /// <summary>Each repository keeps its own message and amend choice. They must never be used in another one.</summary>
    private void SwitchDraft()
    {
        if (_repository is not null) _drafts[_repository] = (CommitMessage, Amend);
        _repository = Repository;
        var draft = _drafts.GetValueOrDefault(Repository, ("", false));
        CommitMessage = draft.Item1;
        Amend = draft.Item2;
        if (Amend) FillAmendMessage(); // The user may have switched away before the message had loaded.
    }

    partial void OnAmendChanged(bool value)
    {
        if (value && IsReady) FillAmendMessage();
    }

    private async void FillAmendMessage()
    {
        if (CommitMessage.Length > 0) return;
        var repository = Repository;
        try
        {
            if (await history.GetCommitsAsync(repository, 0, 1) is [var last] && CommitMessage.Length == 0 && Amend && Repository == repository)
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
        else
        {
            _shown = null;
            Diff.Clear();
        }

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
