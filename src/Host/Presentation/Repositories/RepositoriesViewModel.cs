namespace VersionSidekick.Presentation.Repositories;

/// <summary>The Repositories document: the user's list in groups, with open, clone, create, refresh and fetch.</summary>
public partial class RepositoriesViewModel : DocumentViewModel
{
    private const int RefreshLimit = 4;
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
            _ = RefreshAsync([.. _rows.Values.Where(r => !known.Contains(r))]);
            if (!saved) session.Notify("Your repository list could not be saved. VersionSidekick will try again with the next change.");
        };
        Build();
    }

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

    public async Task OpenAsync(string path)
    {
        if (!await Session.RunAsync($"Open {path}", "Repository opened", async _ => await OpenCoreAsync(path)) && _rows.TryGetValue(path, out var row))
            await RefreshAsync([row]);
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

    public void Remove(RepositoryViewModel row)
    {
        List.Remove(row.FullPath);
        Session.Notify($"Removed {row.Name} from the list. Its files were not changed.");
    }

    public IReadOnlyList<GroupChoiceViewModel> GetGroupChoices(RepositoryViewModel row) =>
    [
        .. List.GetGroups().Select(g => new GroupChoiceViewModel(g, () => List.SetGroup(row.FullPath, g), g.Equals(row.Entry.Group, StringComparison.OrdinalIgnoreCase))),
        new GroupChoiceViewModel("No group", () => List.SetGroup(row.FullPath, null), row.Entry.Group is null),
        new GroupChoiceViewModel("New group…", () =>
        {
            if (Session.Dialogs.Prompt("New group", $"Group for {row.Name}:", "Move") is { Length: > 0 } name) List.SetGroup(row.FullPath, name);
        }),
    ];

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

    /// <summary>Fetches one repository at a time, so that sign-in windows never pile up. One failure does not stop the others.</summary>
    public async Task FetchAsync(IReadOnlyList<RepositoryViewModel> rows)
    {
        if (rows.Count == 0 || Session.IsBusy) return;
        int fetched = 0, failed = 0, noRemote = 0;
        var isCancelled = false;
        foreach (var row in rows) row.ShowFetch("Waiting");
        await Session.RunAsync(rows.Count == 1 ? $"git fetch in {rows[0].Name}" : $"git fetch in {rows.Count} repositories", Summarize, async ct =>
        {
            for (var i = 0; i < rows.Count && !isCancelled; i++)
            {
                var row = rows[i];
                var title = $"Fetching {i + 1} of {rows.Count}: {row.Name}";
                Session.CreateProgress().Report(title);
                row.ShowFetch("Fetching…");
                try
                {
                    ct.ThrowIfCancellationRequested();
                    // Git reports success when there is nothing to fetch from.
                    if ((await _sync.GetRemotesAsync(row.FullPath, ct)).Count == 0)
                    {
                        noRemote++;
                        row.ShowFetch("No remote");
                    }
                    else
                    {
                        await _sync.FetchAsync(row.FullPath, Session.CreateProgress($"{title} — "), ct);
                        Session.SetFetched(row.FullPath);
                        fetched++;
                        row.ShowFetch("Fetched");
                    }
                }
                catch (GitException ex)
                {
                    failed++;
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

        OperationResult Summarize() => new(Describe(), failed > 0 ? OutputKind.Error : isCancelled || fetched == 0 ? OutputKind.Warning : OutputKind.Normal);

        string Describe()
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

    /// <summary>Rebuilds the rows from the list, the filter and the collapsed groups.</summary>
    public void Build()
    {
        var entries = List.GetAll();
        foreach (var entry in entries) GetRow(entry.Path).Entry = entry;
        var recent = _recent.GetAll().Select(GetRow).ToList();
        if (!recent.SequenceEqual(Recent)) Recent = recent;

        var kept = entries.Select(e => e.Path).Concat(recent.Select(r => r.FullPath)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (Session.Repository is { } open) kept.Add(open);
        foreach (var path in _rows.Keys.Where(p => !kept.Contains(p)).ToList()) _rows.Remove(path);
        foreach (var row in _rows.Values)
        {
            row.IsOpen = row.FullPath.Equals(Session.Repository, StringComparison.OrdinalIgnoreCase);
            row.ListChanged();
        }

        var isSearching = Filter.Trim().Length > 0;
        var unnamed = List.GetGroups().Count > 0 ? "No group" : "All repositories";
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
        catch (GitException ex)
        {
            if (row.IsLatest(refresh)) row.ShowProblem(ex);
        }
        finally
        {
            _refreshes.Release();
        }
    }

    private RepositoryViewModel GetRow(string path)
    {
        if (!_rows.TryGetValue(path, out var row)) _rows[path] = row = new RepositoryViewModel(path, Session, this);
        return row;
    }
}
