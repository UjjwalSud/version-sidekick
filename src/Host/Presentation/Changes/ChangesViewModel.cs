namespace VersionSidekick.Presentation.Changes;

/// <summary>The Git Changes panel: stage, commit, discard and resolve conflicts.</summary>
public partial class ChangesViewModel(RepositorySession session, IChangeService changes, IHistoryService history, IConflictService conflicts, DiffSettings settings)
    : ScreenViewModel(session)
{
    private const double IndentWidth = 12;
    private readonly HashSet<string> _collapsed = [];
    private readonly Dictionary<string, (string Message, bool Amend)> _drafts = new(StringComparer.OrdinalIgnoreCase);
    private IReadOnlyList<WorkingFileViewModel> _staged = [], _unstaged = [], _conflicted = [], _shownStaged = [], _shownUnstaged = [];
    private string? _repository;
    private WorkingFileViewModel? _shown;
    private bool _loading;

    public DiffViewModel Diff { get; } = new(session, settings);

    /// <summary>Section headings, folders and files in one list, so that long lists scroll smoothly.</summary>
    [ObservableProperty] public partial IReadOnlyList<object> Rows { get; private set; } = [];

    [ObservableProperty] public partial object? SelectedRow { get; set; }

    [ObservableProperty] public partial int Count { get; private set; }

    /// <summary>Limits the files shown, and what the folder and section buttons affect. Never limits a commit.</summary>
    [ObservableProperty] public partial string Filter { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsList))]
    public partial bool IsTree { get; set; } = session.Settings.Current.IsChangesTree;

    public bool IsList
    {
        get => !IsTree;
        set => IsTree = !value;
    }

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
    [ObservableProperty] public partial bool HasCounts { get; private set; }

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
        if (_repository != Repository)
        {
            SwitchDraft();
            _loading = true;
            Filter = "";
            _loading = false;
        }
        Operation = status.Operation;
        HasCounts = status.Ahead + status.Behind > 0;
        SyncText = status.Upstream is null ? status.Ahead > 0 ? $"Not published · ↑ {status.Ahead}" : "Not published" : $"↓ {status.Behind} incoming · ↑ {status.Ahead} outgoing";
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

    /// <param name="folder">The folder that holds the files, if there are several.</param>
    public async Task DiscardAsync(IReadOnlyList<FileChange> files, string folder = "")
    {
        var added = files.Count(f => f.Kind == ChangeKind.Untracked);
        var message = files.Count == 1 ? $"Your changes to {files[0].Path} will be permanently lost."
            : $"Your changes to {files.Count} files in {folder.Replace('/', '\\')} will be permanently lost."
            + (added == 0 ? "" : added == files.Count ? " All of them are new files and will be deleted."
                : added == 1 ? " 1 of them is a new file and will be deleted." : $" {added} of them are new files and will be deleted.");
        if (Session.Dialogs.Confirm("Discard changes", message, "Discard"))
            await Session.RunAsync("git restore", "Changes discarded", _ => changes.DiscardAsync(Repository, files));
    }

    public async Task ResolveAsync(FileChange file, ConflictSide side) =>
        await Session.RunAsync($"git checkout --{side.ToString().ToLowerInvariant()}", $"Resolved using {side.ToString().ToLowerInvariant()}",
            _ => conflicts.ResolveConflictAsync(Repository, file, side));

    [RelayCommand(CanExecute = nameof(IsReady))]
    private Task StageAllAsync() => ToggleStageAsync([.. _shownUnstaged.Select(f => f.Change)], staged: false);

    [RelayCommand(CanExecute = nameof(IsReady))]
    private Task UnstageAllAsync() => ToggleStageAsync([.. _shownStaged.Select(f => f.Change)], staged: true);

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

    /// <summary>Opens or closes a section or folder.</summary>
    public void Toggle(string key)
    {
        if (!_collapsed.Remove(key)) _collapsed.Add(key);
        BuildRows();
    }

    /// <summary>Runs on Enter.</summary>
    [RelayCommand]
    private void ActivateSelected()
    {
        if (SelectedRow is WorkingFileViewModel file) OnSelectedRowChanged(file);
        else ToggleSelected(null);
    }

    /// <summary>Runs on the right arrow.</summary>
    [RelayCommand]
    private void ExpandSelected() => ToggleSelected(isExpanded: false);

    /// <summary>Runs on the left arrow.</summary>
    [RelayCommand]
    private void CollapseSelected() => ToggleSelected(isExpanded: true);

    /// <param name="isExpanded">Only acts on a row in this state, or on any if null.</param>
    private void ToggleSelected(bool? isExpanded)
    {
        if (SelectedRow is ChangeGroupViewModel group && group.IsExpanded == (isExpanded ?? group.IsExpanded)) group.ToggleCommand.Execute(null);
        else if (SelectedRow is ChangeFolderViewModel folder && folder.IsExpanded == (isExpanded ?? folder.IsExpanded)) folder.ToggleCommand.Execute(null);
    }

    partial void OnFilterChanged(string value)
    {
        if (!_loading) BuildRows();
    }

    partial void OnIsTreeChanged(bool value)
    {
        Session.Settings.Update(s => s with { IsChangesTree = value });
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
            Session.ShowError("Read the last commit message", ex);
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
        var selected = SelectedRow;
        var filter = Filter.Trim();
        List<object> rows = [];
        if (_conflicted.Count > 0) AddGroup("Conflicts", _conflicted, null, null);
        _shownStaged = AddGroup("Staged changes", _staged, filter.Length > 0 ? "Unstage shown" : "Unstage all", UnstageAllCommand);
        _shownUnstaged = AddGroup("Changes", _unstaged, filter.Length > 0 ? "Stage shown" : "Stage all", StageAllCommand);

        // Keep the same row and file, or show the first file. This must not open the comparison by itself.
        var shown = selected as WorkingFileViewModel ?? _shown;
        List<WorkingFileViewModel> files = [.. _conflicted, .. _staged, .. _unstaged];
        var file = files.Find(f => f.Path == shown?.Path && f.IsStaged == shown.IsStaged)
            ?? files.Find(f => f.Path == shown?.Path) ?? files.FirstOrDefault();
        _loading = true;
        Rows = rows;
        SelectedRow = selected switch
        {
            WorkingFileViewModel => rows.Find(r => r == file),
            ChangeFolderViewModel folder => rows.Find(r => r is ChangeFolderViewModel f && f.Key == folder.Key),
            ChangeGroupViewModel group => rows.Find(r => r is ChangeGroupViewModel g && g.Key == group.Key),
            _ => null,
        };
        _loading = false;
        if (file is null)
        {
            _shown = null;
            Diff.Clear();
        }
        else if (file != _shown) ShowDiff(file);

        IReadOnlyList<WorkingFileViewModel> AddGroup(string title, IReadOnlyList<WorkingFileViewModel> all, string? action, IRelayCommand? command)
        {
            IReadOnlyList<WorkingFileViewModel> group = [.. all.Where(f => f.Path.Contains(filter.Replace('\\', '/'), StringComparison.OrdinalIgnoreCase))];
            var isExpanded = IsExpanded(title);
            rows.Add(new ChangeGroupViewModel(title, group, all.Count, isExpanded, action, new RelayCommand(() => Toggle(title)), command));
            if (!isExpanded) return group;
            if (IsTree)
            {
                ChangeTree.Walk(group, (folder, inside, depth) =>
                {
                    var key = $"{Repository}|{title}|{folder.Path}";
                    rows.Add(new ChangeFolderViewModel(key, folder, inside, depth * IndentWidth, IsExpanded(key), Session, this));
                    return IsExpanded(key);
                }, (item, depth) => AddFile(item, depth * IndentWidth, ""));
            }
            else foreach (var item in group) AddFile(item, 0, item.Path[..Math.Max(0, item.Path.TrimEnd('/').LastIndexOf('/'))].Replace('/', '\\'));
            return group;
        }

        void AddFile(WorkingFileViewModel item, double indent, string folder)
        {
            (item.Indent, item.FolderText) = (indent, folder);
            rows.Add(item);
        }

        // A filter would be of little use if its results were hidden.
        bool IsExpanded(string key) => filter.Length > 0 || !_collapsed.Contains(key);
    }

    private void ShowDiff(WorkingFileViewModel file)
    {
        _shown = file;
        _ = Diff.ShowFileAsync(file.Change, file.IsStaged ? "HEAD" : "Index", file.IsStaged ? "Index" : "Working tree",
            ct => changes.GetFileDiffAsync(Repository, file.Change, file.IsStaged, ct),
            ct => changes.GetImagesAsync(Repository, file.Change, file.IsStaged, ct));
    }
}
