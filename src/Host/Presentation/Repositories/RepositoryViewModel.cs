namespace VersionSidekick.Presentation.Repositories;

/// <summary>A repository in the list, with its status and actions.</summary>
public partial class RepositoryViewModel(string path, RepositorySession session, RepositoriesViewModel owner) : ObservableObject
{
    private const string NotLoaded = "…";
    private int _refresh;

    public string Name { get; } = Path.GetFileName(path) is { Length: > 0 } name ? name : path;

    public string FullPath { get; } = path;

    public PathViewModel Location { get; } = new(path, session);

    /// <summary>Tells repositories and folder headings apart in the list.</summary>
    public bool IsGroup => false;

    /// <summary>What the user chose for this repository.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFavourite), nameof(IsPinned), nameof(FavouriteText), nameof(PinText))]
    public partial RegisteredRepository Entry { get; set; } = new(path);

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RemoveCommand))]
    public partial bool IsOpen { get; set; }

    [ObservableProperty] public partial string Branch { get; private set; } = NotLoaded;

    [ObservableProperty] public partial string SyncText { get; private set; } = "";
    [ObservableProperty] public partial bool HasCounts { get; private set; }

    /// <summary>Whether it is a second folder of another repository, once the status is known.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Icon))]
    public partial bool IsWorktree { get; private set; }

    public string Icon => IsWorktree ? "worktree" : "repo";

    /// <summary>The number of incoming commits, as of the last fetch.</summary>
    public int Incoming { get; private set; }

    /// <summary>Whether the status has been read, successfully or not.</summary>
    public bool IsLoaded => Branch != NotLoaded;

    [ObservableProperty] public partial string ChangesText { get; private set; } = "";

    /// <summary>True when there is something to pull, push or commit.</summary>
    [ObservableProperty] public partial bool NeedsAttention { get; private set; }

    /// <summary>Why the status is not known, or empty.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LocateCommand))]
    public partial string Problem { get; private set; } = "";

    /// <summary>Progress or result of the last fetch or pull of several repositories, or empty.</summary>
    [ObservableProperty] public partial string FetchText { get; private set; } = "";

    /// <summary>Why it failed or was left as it is, or null.</summary>
    [ObservableProperty] public partial string? FetchError { get; private set; }

    public bool IsFavourite => Entry.IsFavourite;

    public bool IsPinned => Entry.IsPinned;

    public string FavouriteText => IsFavourite ? "Remove from favourites" : "Add to favourites";

    public string PinText => IsPinned ? "Unpin" : "Pin to the top";

    /// <summary>Read out by screen readers.</summary>
    public string Summary => string.Join(", ", new[]
    {
        Name, IsWorktree ? "worktree" : "", IsOpen ? "open" : "", IsPinned ? "pinned" : "", IsFavourite ? "favourite" : "", Problem.Length > 0 ? Problem : Branch,
        SyncText.Replace("↓", "incoming").Replace("↑", "outgoing"), ChangesText, FetchText, FetchError,
    }.Where(t => !string.IsNullOrEmpty(t)));

    public IReadOnlyList<GroupChoiceViewModel> GroupChoices => owner.GetGroupChoices(this);

    /// <summary>Commands that must wait for the operation in progress.</summary>
    public IEnumerable<IRelayCommand> SessionCommands => [OpenCommand, FetchCommand, LocateCommand, RemoveCommand];

    private bool IsIdle => !session.IsBusy;

    private bool CanMoveUp => owner.List.CanMoveBy(FullPath, -1);

    private bool CanMoveDown => owner.List.CanMoveBy(FullPath, 1);

    private bool CanLocate => IsIdle && Problem.Length > 0;

    /// <summary>Removing the open repository opens another one, which has to wait for the operation in progress.</summary>
    private bool CanRemove => IsIdle || !IsOpen;

    /// <summary>True if the name, folder or path contains the text.</summary>
    public bool Matches(string text)
    {
        var part = text.Trim();
        return new[] { Name, Entry.Group ?? "", FullPath }.Any(t => t.Contains(part, StringComparison.CurrentCultureIgnoreCase));
    }

    /// <summary>Call before reading the status. Only the result of the latest refresh is shown.</summary>
    public int BeginRefresh() => ++_refresh;

    public bool IsLatest(int refresh) => refresh == _refresh;

    public void ShowStatus(RepositoryStatus status)
    {
        var changes = status.Staged.Concat(status.Unstaged).Concat(status.Conflicted).Select(f => f.Path).Distinct().Count();
        Problem = "";
        Branch = status.Branch ?? "Detached HEAD";
        SyncText = status.Upstream is not null ? $"↓ {status.Behind}  ↑ {status.Ahead}"
            : status.Branch is null ? ""
            : status.Ahead > 0 ? $"Not published · ↑ {status.Ahead}" : "Not published";
        ChangesText = changes switch { 0 => "Clean", 1 => "1 change", _ => $"{changes} changes" };
        HasCounts = status.Behind + status.Ahead > 0;
        Incoming = status.Behind;
        IsWorktree = status.IsWorktree;
        NeedsAttention = changes > 0 || HasCounts;
        OnPropertyChanged(nameof(Summary));
    }

    public void ShowProblem(Exception error)
    {
        (Branch, SyncText, ChangesText, HasCounts, NeedsAttention, Incoming) = ("", "", "", false, false, 0);
        Problem = error is GitException { Kind: GitErrorKind.FolderNotFound } ? "Folder not found" : ErrorText.For(error);
        OnPropertyChanged(nameof(Summary));
    }

    public void ShowFetch(string text, string? error = null)
    {
        (FetchText, FetchError) = (text, error);
        OnPropertyChanged(nameof(Summary));
    }

    /// <summary>The folders to choose from, and whether it can move, depend on the whole list.</summary>
    public void ListChanged()
    {
        MoveUpCommand.NotifyCanExecuteChanged();
        MoveDownCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(GroupChoices));
        OnPropertyChanged(nameof(Summary));
    }

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private Task OpenAsync() => owner.OpenAsync(FullPath);

    [RelayCommand]
    private Task RefreshAsync() => owner.RefreshAsync([this]);

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private Task FetchAsync() => owner.FetchAsync([this]);

    [RelayCommand(CanExecute = nameof(CanLocate))]
    private Task LocateAsync() => owner.LocateAsync(this);

    [RelayCommand]
    private void ToggleFavourite() => owner.List.SetFavourite(FullPath, !IsFavourite);

    [RelayCommand]
    private void TogglePin() => owner.List.SetPinned(FullPath, !IsPinned);

    [RelayCommand(CanExecute = nameof(CanMoveUp))]
    private void MoveUp() => owner.List.MoveBy(FullPath, -1);

    [RelayCommand(CanExecute = nameof(CanMoveDown))]
    private void MoveDown() => owner.List.MoveBy(FullPath, 1);

    [RelayCommand(CanExecute = nameof(CanRemove))]
    private Task RemoveAsync() => owner.RemoveAsync(this);
}
