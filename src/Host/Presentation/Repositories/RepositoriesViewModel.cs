namespace VersionSidekick.Presentation.Repositories;

/// <summary>The Repositories document: the user's list in groups, with open, clone, create, refresh and fetch.</summary>
public partial class RepositoriesViewModel : DocumentViewModel
{
    private const int RefreshLimit = 4;

    /// <summary>The most repositories that a summary names.</summary>
    private const int MaxNames = 3;
    private readonly IRepositoryService _repositories;
    private readonly ISyncService _sync;
    private readonly IRecentRepositories _recent;
    private readonly SemaphoreSlim _refreshes = new(RefreshLimit);

    // Rows are kept, so that their status does not flicker when the list changes.
    private readonly Dictionary<string, RepositoryViewModel> _rows = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, RepositoryGroupViewModel> _groups = new(StringComparer.OrdinalIgnoreCase);
    private IReadOnlyList<RepositoryViewModel> _shown = [];

    public RepositoriesViewModel(RepositorySession session, IRepositoryService repositories, ISyncService sync, IRecentRepositories recent, WorkspaceList list)
        : base(session, "Repositories", "repo", canClose: true)
    {
        (_repositories, _sync, _recent, List) = (repositories, sync, recent, list);
        Finder = new FindRepositoriesViewModel(session, repositories, list);
        Picker = new RepositoryPickerViewModel(this);
        list.Changed += saved =>
        {
            var known = _rows.Values.ToHashSet();
            Build();
            // Only new ones. The others are read by RefreshUnreadAsync, after the open repository.
            _ = RefreshAsync([.. _rows.Values.Where(r => !known.Contains(r))]);
            if (!saved) session.Notify("Your repository list could not be saved. VersionSidekick will try again with the next change.");
        };
        Build();
    }

    /// <summary>Raised when the status of a repository was read.</summary>
    public event Action? StatusChanged;

    public WorkspaceList List { get; }

    public FindRepositoriesViewModel Finder { get; }

    public RepositoryPickerViewModel Picker { get; }

    /// <summary>Group headings and repositories in one list, so that long lists scroll smoothly.</summary>
    [ObservableProperty] public partial IReadOnlyList<object> Rows { get; private set; } = [];

    [ObservableProperty] public partial object? SelectedRow { get; set; }

    [ObservableProperty] public partial IReadOnlyList<RepositoryViewModel> Recent { get; private set; } = [];

    [ObservableProperty] public partial string Filter { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsShowingAll))]
    public partial bool IsFavouritesOnly { get; set; }

    public bool IsShowingAll
    {
        get => !IsFavouritesOnly;
        set => IsFavouritesOnly = !value;
    }

    /// <summary>Shown instead of an empty list.</summary>
    [ObservableProperty] public partial string EmptyText { get; private set; } = "";

    protected override IEnumerable<IRelayCommand> Commands =>
    [
        BrowseCommand, CloneCommand, CreateCommand, FetchAllCommand,
        .. _rows.Values.SelectMany(r => r.SessionCommands), .. _groups.Values.SelectMany(g => g.SessionCommands),
    ];

    private bool IsIdle => !Session.IsBusy;

    public override Task LoadAsync(RepositoryStatus status)
    {
        List.Reload();
        Build();
        if (_rows.TryGetValue(Repository, out var row))
        {
            row.BeginRefresh();
            row.ShowStatus(status);
            StatusChanged?.Invoke();
        }
        return Task.CompletedTask;
    }

    /// <summary>The whole list, sorted by name.</summary>
    public IReadOnlyList<RepositoryViewModel> GetAll() =>
        [.. List.GetAll().Select(r => GetRow(r.Path)).OrderBy(r => r.Name, StringComparer.CurrentCultureIgnoreCase)];

    /// <summary>The whole list in the user's order. The open repository is at the end if it was removed from the list.</summary>
    public IReadOnlyList<RepositoryViewModel> GetInOrder()
    {
        var paths = List.GetAll().Select(r => r.Path).ToList();
        if (Session.Repository is { } open && !List.Contains(open)) paths.Add(open);
        return [.. paths.Select(GetRow)];
    }

    /// <summary>Returns true if the repository was opened and could be shown.</summary>
    public async Task<bool> OpenAsync(string path)
    {
        if (await Session.RunAsync($"Open {path}", "Repository opened", async _ => await OpenCoreAsync(path))) return true;
        if (_rows.TryGetValue(path, out var row)) await RefreshAsync([row]);
        return false;
    }

    /// <summary>Opens a repository instead of a folder that no longer exists, which is also removed from the list. Call during an operation.</summary>
    public async Task ReplaceAsync(string folder, string path)
    {
        await OpenCoreAsync(path);
        List.Remove(folder);
    }

    /// <summary>Points a moved repository to its new folder.</summary>
    public async Task LocateAsync(RepositoryViewModel row)
    {
        if (Session.Dialogs.PickFolder($"Locate {row.Name}") is not { } folder) return;
        var result = "";
        await Session.RunAsync($"Locate {row.Name}", () => result, async ct =>
        {
            var root = await _repositories.OpenAsync(folder, ct);
            if (!root.Equals(row.FullPath, StringComparison.OrdinalIgnoreCase) && List.Contains(root))
            {
                result = $"{Path.GetFileName(root)} is already in the list. Nothing was changed.";
                return;
            }
            List.Relocate(row.FullPath, root);
            result = $"Found {Path.GetFileName(root)}";
            await RefreshAsync([GetRow(root)]); // The folder may be the same one, on a drive that was connected again.
        });
    }

    /// <summary>Takes a repository off the list, after a question. If it is the open one, another one is opened instead.</summary>
    public async Task RemoveAsync(RepositoryViewModel row)
    {
        if (!Session.Dialogs.Confirm("Remove from list", $"Remove {row.Name} from the list? Its folder stays on this computer and nothing in it changes. You can open it again later.", "Remove")) return;
        if (!row.IsOpen)
        {
            List.Remove(row.FullPath);
            Session.Notify($"Removed {row.Name} from the list. Its files were not changed.");
            return;
        }

        var result = $"Removed {row.Name} from the list. It stays on screen until you open another repository.";
        await Session.RunAsync($"Remove {row.Name} from the list", () => result, async _ =>
        {
            // The most recent one first. One that cannot be opened, such as a moved folder, is skipped.
            var others = Recent.Where(r => List.Contains(r.FullPath)).Concat(GetInOrder()).Distinct().Where(r => r != row).ToList();
            foreach (var other in others)
            {
                try
                {
                    await OpenCoreAsync(other.FullPath);
                    result = $"Removed {row.Name} from the list and opened {other.Name}. No files were changed.";
                    break;
                }
                catch (GitException ex)
                {
                    Session.Record($"Open {other.FullPath}", ex);
                }
            }
            List.Remove(row.FullPath);
        });
    }

    public IReadOnlyList<GroupChoiceViewModel> GetGroupChoices(RepositoryViewModel row) =>
    [
        .. List.GetFolders().Select(f => new GroupChoiceViewModel(f, () => List.Move(row.FullPath, f, null), f.Equals(row.Entry.Group, StringComparison.OrdinalIgnoreCase))),
        new GroupChoiceViewModel("No folder", () => List.Move(row.FullPath, null, null), row.Entry.Group is null),
        new GroupChoiceViewModel("New folder…", () =>
        {
            if (Session.Dialogs.Prompt("New folder", $"Folder for {row.Name}:", "Move") is { Length: > 0 } name) List.Move(row.FullPath, name, null);
        }),
    ];

    [RelayCommand]
    private void NewFolder()
    {
        if (Session.Dialogs.Prompt("New folder", "Name of the new folder:", "Create") is not { Length: > 0 } name) return;
        if (!List.AddFolder(name)) Session.Notify($"There is already a folder named {name}.");
    }

    public void RenameFolder(string folder)
    {
        if (Session.Dialogs.Prompt("Rename folder", $"New name for {folder}:", "Rename") is { Length: > 0 } name) List.RenameFolder(folder, name);
    }

    public void RemoveFolder(string folder)
    {
        if (Session.Dialogs.Confirm("Remove folder", $"Remove {folder} from the list? Its repositories stay in the list, without a folder. Nothing on disk is deleted.", "Remove folder"))
            List.RemoveFolder(folder);
    }

    /// <summary>Reads the status of the repositories in the list that have none yet. Folders show their incoming commits, and worktrees have their own icon.</summary>
    public Task RefreshUnreadAsync() => RefreshAsync([.. List.GetAll().Select(r => GetRow(r.Path)).Where(r => !r.IsLoaded)]);

    /// <summary>Reads the status of several repositories in the background, a few at a time.</summary>
    public Task RefreshAsync(IReadOnlyList<RepositoryViewModel> rows)
    {
        if (IsIdle) foreach (var row in rows) row.ShowFetch("");
        return Task.WhenAll(rows.Select(RefreshRowAsync));
    }

    /// <summary>Call when the document is shown.</summary>
    [RelayCommand]
    public Task RefreshShownAsync()
    {
        List.Reload();
        Build();
        return RefreshAsync(_shown);
    }

    public Task FetchAsync(IReadOnlyList<RepositoryViewModel> rows)
    {
        int fetched = 0, noRemote = 0;
        return RunEachAsync(rows, "git fetch", "Fetching", async (row, progress, ct) =>
        {
            // Git reports success when there is nothing to fetch from.
            if ((await _sync.GetRemotesAsync(row.FullPath, ct)).Count == 0)
            {
                noRemote++;
                row.ShowFetch("No remote");
                return;
            }
            await _sync.FetchAsync(row.FullPath, progress, ct);
            Session.SetFetched(row.FullPath);
            fetched++;
            row.ShowFetch("Fetched");
        }, (failed, isCancelled) => new OperationResult(Describe(failed.Count, isCancelled),
            failed.Count > 0 ? OutputKind.Error : isCancelled || fetched == 0 ? OutputKind.Warning : OutputKind.Normal));

        string Describe(int failed, bool isCancelled)
        {
            if (rows.Count == 1 && !isCancelled)
                return failed > 0 ? $"{rows[0].Name}: {rows[0].FetchError}" : noRemote > 0 ? $"{rows[0].Name} has no remote" : $"Fetched {rows[0].Name}";
            List<string> problems = [];
            if (failed > 0) problems.Add($"{failed} failed");
            if (noRemote > 0) problems.Add(noRemote == 1 ? "1 has no remote" : $"{noRemote} have no remote");
            var details = problems.Count > 0 ? $" {string.Join(", ", problems)}." : "";
            return $"{(isCancelled ? "Cancelled. " : "")}Fetched {fetched} of {rows.Count}.{details}";
        }
    }

    /// <summary>Pulls where the branch only has to move forward. Repositories that need more are left as they are and named in the summary.</summary>
    public Task PullAsync(IReadOnlyList<RepositoryViewModel> rows)
    {
        List<string> pulled = [], upToDate = [], diverged = [], nothing = [];
        return RunEachAsync(rows, "git pull", "Pulling", async (row, progress, ct) =>
        {
            var outcome = await _sync.PullForwardAsync(row.FullPath, progress, ct);
            if (outcome != PullOutcome.NothingToPullFrom) Session.SetFetched(row.FullPath);
            var (names, text, reason) = outcome switch
            {
                PullOutcome.Updated => (pulled, "Pulled", null),
                PullOutcome.UpToDate => (upToDate, "Up to date", null),
                PullOutcome.Diverged => (diverged, "Not pulled", "You and the remote both have new commits. Open the repository and pull it on its own."),
                _ => (nothing, "Not pulled", "The branch has nothing to pull from, because it is not published."),
            };
            names.Add(row.Name);
            row.ShowFetch(text, reason);
            if (reason is not null) Session.Write($"{row.Name}: {reason}", OutputKind.Warning);
        }, (failed, isCancelled) => new OperationResult(Describe(failed, isCancelled),
            failed.Count > 0 ? OutputKind.Error : isCancelled || diverged.Count + nothing.Count > 0 ? OutputKind.Warning : OutputKind.Normal));

        string Describe(IReadOnlyList<string> failed, bool isCancelled)
        {
            List<string> parts = [];
            if (isCancelled) parts.Add("Cancelled.");
            parts.Add(upToDate.Count == rows.Count ? "Already up to date." : $"Pulled {pulled.Count} of {rows.Count}.");
            if (upToDate.Count > 0 && upToDate.Count < rows.Count) parts.Add(upToDate.Count == 1 ? "1 was already up to date." : $"{upToDate.Count} were already up to date.");
            if (diverged.Count > 0) parts.Add($"{Names(diverged)} {(diverged.Count == 1 ? "needs its own pull." : "need their own pull.")}");
            if (nothing.Count > 0) parts.Add($"{Names(nothing)} {(nothing.Count == 1 ? "has" : "have")} nothing to pull from.");
            if (failed.Count > 0) parts.Add($"{Names(failed)} failed.");
            return string.Join(' ', parts);
        }

        static string Names(IReadOnlyList<string> names) => names.Count <= MaxNames ? string.Join(", ", names) : $"{names.Count} repositories";
    }

    /// <summary>Runs an operation in one repository at a time, so that sign-in windows never pile up. One failure does not stop the others.</summary>
    /// <param name="summarize">Gets the names of those that failed, and whether the user cancelled.</param>
    private async Task RunEachAsync(IReadOnlyList<RepositoryViewModel> rows, string command, string doing,
        Func<RepositoryViewModel, IProgress<string>, CancellationToken, Task> operation, Func<IReadOnlyList<string>, bool, OperationResult> summarize)
    {
        if (rows.Count == 0 || Session.IsBusy) return;
        List<string> failed = [];
        var isCancelled = false;
        foreach (var row in rows) row.ShowFetch("Waiting");
        await Session.RunAsync(rows.Count == 1 ? $"{command} in {rows[0].Name}" : $"{command} in {rows.Count} repositories", () => summarize(failed, isCancelled), async ct =>
        {
            for (var i = 0; i < rows.Count && !isCancelled; i++)
            {
                var row = rows[i];
                var title = $"{doing} {i + 1} of {rows.Count}: {row.Name}";
                Session.CreateProgress().Report(title);
                row.ShowFetch($"{doing}…");
                try
                {
                    ct.ThrowIfCancellationRequested();
                    await operation(row, Session.CreateProgress($"{title} — "), ct);
                }
                catch (GitException ex)
                {
                    failed.Add(row.Name);
                    Session.Record($"{command} in {row.FullPath}", ex);
                    Session.Write($"{row.Name}: {ex.Message}", ErrorText.KindOf(ex));
                    row.ShowFetch("Failed", ErrorText.For(ex));
                }
                catch (OperationCanceledException)
                {
                    isCancelled = true;
                    foreach (var skipped in rows.Skip(i)) skipped.ShowFetch("Skipped");
                    continue;
                }
                await RefreshRowAsync(row);
            }
        }, canCancel: true);
    }

    /// <summary>Rebuilds the rows from the list, the filter and the collapsed groups.</summary>
    public void Build()
    {
        var entries = List.GetAll();
        foreach (var entry in entries) GetRow(entry.Path).Entry = entry;
        var recent = _recent.GetAll().Select(GetRow).ToList();
        if (!recent.SequenceEqual(Recent)) Recent = recent;

        var kept = entries.Select(e => e.Path).Concat(recent.Select(r => r.FullPath)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (Session.Repository is { } open)
        {
            kept.Add(open);
            // Removed from the list, and so no longer in a folder.
            if (!List.Contains(open)) GetRow(open).Entry = new RegisteredRepository(open);
        }
        foreach (var path in _rows.Keys.Where(p => !kept.Contains(p)).ToList()) _rows.Remove(path);
        foreach (var row in _rows.Values)
        {
            row.IsOpen = row.FullPath.Equals(Session.Repository, StringComparison.OrdinalIgnoreCase);
            row.ListChanged();
        }

        var isSearching = Filter.Trim().Length > 0;
        var unnamed = List.GetFolders().Count > 0 ? "No folder" : "All repositories";
        List<object> rows = [];
        List<RepositoryViewModel> shown = [];
        foreach (var group in GetAll().Where(r => (!IsFavouritesOnly || r.IsFavourite) && r.Matches(Filter))
            .GroupBy(r => r.Entry.Group ?? "", StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => g.Key.Length == 0).ThenBy(g => g.Key, StringComparer.CurrentCultureIgnoreCase))
        {
            if (!_groups.TryGetValue(group.Key, out var heading) || heading.Name != group.Key)
                _groups[group.Key] = heading = new RepositoryGroupViewModel(group.Key, Session, this);
            heading.Show([.. group.OrderBy(r => !r.IsPinned)], unnamed);
            shown.AddRange(heading.Repositories);
            rows.Add(heading);
            if (heading.IsExpanded || isSearching) rows.AddRange(heading.Repositories);
        }
        _shown = shown;
        if (!rows.SequenceEqual(Rows))
        {
            var selected = SelectedRow;
            Rows = rows;
            SelectedRow = rows.Find(r => r == selected);
        }
        EmptyText = shown.Count > 0 ? "" : entries.Count == 0
            ? "No repositories yet. Open, clone or create one, or find those in a folder." : "No repository matches the filter.";
    }

    partial void OnFilterChanged(string value) => Build();

    partial void OnIsFavouritesOnlyChanged(bool value) => Build();

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private Task FetchAllAsync() => FetchAsync(_shown);

    /// <summary>Runs on Enter.</summary>
    [RelayCommand]
    private void ActivateSelected()
    {
        if (SelectedRow is RepositoryViewModel row) row.OpenCommand.Execute(null);
        else (SelectedRow as RepositoryGroupViewModel)?.ToggleCommand.Execute(null);
    }

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private async Task BrowseAsync()
    {
        if (Session.Dialogs.PickFolder("Open repository") is { } folder) await OpenAsync(folder);
    }

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private async Task CloneAsync()
    {
        if (Session.Dialogs.Prompt("Clone repository", "Repository URL:", "Next") is not { Length: > 0 } url) return;
        if (Session.Dialogs.PickFolder("Clone into this folder") is not { } parent) return;
        var name = Path.GetFileNameWithoutExtension(url.TrimEnd('/').Split('/', '\\', ':')[^1]);
        var target = Path.Combine(parent, name);
        await Session.RunAsync($"git clone into {target}", "Repository cloned", async ct =>
        {
            await _repositories.CloneAsync(url, target, Session.CreateProgress(), ct);
            await OpenCoreAsync(target);
        }, canCancel: true);
    }

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private async Task CreateAsync()
    {
        if (Session.Dialogs.PickFolder("Create a repository in this folder") is not { } folder) return;
        await Session.RunAsync("git init", "Repository created", async ct =>
        {
            await _repositories.InitAsync(folder, ct);
            await OpenCoreAsync(folder);
        });
    }

    private async Task OpenCoreAsync(string path)
    {
        Session.Repository = await _repositories.OpenAsync(path);
        _recent.Add(Session.Repository);
        List.Add([Session.Repository]);
    }

    private async Task RefreshRowAsync(RepositoryViewModel row)
    {
        var refresh = row.BeginRefresh();
        await _refreshes.WaitAsync();
        try
        {
            if (!row.IsLatest(refresh)) return;
            var status = await _repositories.GetStatusAsync(row.FullPath);
            if (row.IsLatest(refresh)) row.ShowStatus(status);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Session.Record($"Read {row.FullPath}", ex);
            if (row.IsLatest(refresh)) row.ShowProblem(ex);
        }
        finally
        {
            _refreshes.Release();
        }
        StatusChanged?.Invoke();
    }

    private RepositoryViewModel GetRow(string path)
    {
        if (!_rows.TryGetValue(path, out var row)) _rows[path] = row = new RepositoryViewModel(path, Session, this);
        return row;
    }
}
