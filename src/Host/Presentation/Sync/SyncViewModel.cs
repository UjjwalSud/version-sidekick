namespace VersionSidekick.Presentation.Sync;

/// <summary>The Incoming / outgoing document, and the fetch, pull and push commands.</summary>
public partial class SyncViewModel(RepositorySession session, ISyncService sync, IHistoryService history, DiffSettings settings)
    : DocumentViewModel(session, "Incoming / outgoing", "compare")
{
    private const string DefaultRemote = "origin";
    private const string NotFetched = "Not fetched in this session";
    private int _behind, _ahead;
    private IReadOnlyList<Commit> _incoming = [], _outgoing = [];

    /// <summary>The commits to push, as of the last load.</summary>
    public IReadOnlyList<Commit> Outgoing => _outgoing;

    public CommitReviewViewModel Review { get; } = new(session, history, settings);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOutgoing), nameof(IsPushOffered))]
    public partial bool IsIncoming { get; set; } = true;

    public bool IsOutgoing
    {
        get => !IsIncoming;
        set => IsIncoming = !value;
    }

    /// <summary>An unpublished branch has nothing to pull from.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPushOffered))]
    public partial bool IsUnpublished { get; private set; }

    /// <summary>Whether the document offers Push or Publish instead of Pull.</summary>
    public bool IsPushOffered => IsOutgoing || IsUnpublished;

    [ObservableProperty] public partial string IncomingText { get; private set; } = "Incoming (0)";
    [ObservableProperty] public partial string OutgoingText { get; private set; } = "Outgoing (0)";
    [ObservableProperty] public partial string PullText { get; private set; } = "Pull";
    [ObservableProperty] public partial string PushText { get; private set; } = "Push";
    [ObservableProperty] public partial bool HasIncoming { get; private set; }
    [ObservableProperty] public partial bool HasOutgoing { get; private set; }

    /// <summary>Whether there is anything to pull or push.</summary>
    [ObservableProperty] public partial bool HasCounts { get; private set; }
    [ObservableProperty] public partial string StatusText { get; private set; } = "";
    [ObservableProperty] public partial string CountsText { get; private set; } = "";
    [ObservableProperty] public partial string LastFetched { get; private set; } = NotFetched;

    protected override IEnumerable<IRelayCommand> Commands => [FetchCommand, PullCommand, PushCommand, CancelCommand];

    /// <summary>Only a branch with commits can be exchanged with a remote.</summary>
    private bool CanSync => IsReady && Session.Status is { Branch: not null, HeadCommit: not null };

    private bool CanCancel => Session.CanCancel;

    public override async Task LoadAsync(RepositoryStatus status)
    {
        LastFetched = Session.GetFetchTime(Repository) is { } time ? $"Last fetched {time:HH:mm}" : NotFetched;
        var published = status.Upstream is not null;
        _incoming = published ? await sync.GetSyncCommitsAsync(Repository, SyncDirection.Incoming) : [];
        _outgoing = status.Ahead > 0 ? await sync.GetSyncCommitsAsync(Repository, SyncDirection.Outgoing) : [];
        (_behind, _ahead) = (status.Behind, status.Ahead);
        int behind = _behind, ahead = _ahead;
        IsUnpublished = !published && status.Branch is not null;
        (HasIncoming, HasOutgoing, HasCounts) = (behind > 0, ahead > 0, behind + ahead > 0);

        IncomingText = $"Incoming ({behind})";
        OutgoingText = $"Outgoing ({ahead})";
        PullText = behind > 0 ? $"Pull ({behind})" : "Pull";
        var push = IsUnpublished ? "Publish" : "Push";
        PushText = ahead > 0 ? $"{push} ({ahead})" : push;
        CountsText = $"↓ {behind} incoming   ↑ {ahead} outgoing";
        StatusText = status.Branch is null ? "No branch is checked out. Switch to a branch, or create one, to pull and push."
            : status.HeadCommit is null ? $"{Session.BranchName} has no commits yet."
            : !published ? $"{Session.BranchName} is not published yet. {(ahead > 0 ? $"{Commits(ahead)} to publish." : "Publish it to compare with the remote.")}"
            : behind + ahead == 0 ? $"{Session.BranchName} is up to date with {status.Upstream}."
            : $"{Session.BranchName} is {behind} behind and {ahead} ahead of {status.Upstream}.";
        ShowCommits();
    }

    partial void OnIsIncomingChanged(bool value) => ShowCommits();

    private void ShowCommits() => Review.SetCommits(IsIncoming ? _incoming : _outgoing);

    [RelayCommand(CanExecute = nameof(IsReady))]
    private async Task FetchAsync()
    {
        var hasRemote = true;
        await Session.RunAsync("git fetch", () => hasRemote ? "Fetch completed. Working files unchanged."
            : new OperationResult("This repository has no remote to fetch from.", OutputKind.Warning), async ct =>
        {
            // Git reports success when there is nothing to fetch from.
            hasRemote = (await sync.GetRemotesAsync(Repository, ct)).Count > 0;
            if (!hasRemote) return;
            await sync.FetchAsync(Repository, Session.CreateProgress(), ct);
            Session.SetFetched(Repository);
        }, canCancel: true);
    }

    [RelayCommand(CanExecute = nameof(CanSync))]
    private async Task PullAsync()
    {
        if (IsUnpublished)
        {
            Session.Warn("This branch is not published yet, so there is nothing to pull. Publish it first.");
            return;
        }
        if (_behind > 0 && !Session.Dialogs.Confirm("Pull", $"Pull {Commits(_behind)} into {Session.BranchName}?", "Pull")) return;
        await Session.RunAsync("git pull", "Pull completed", async ct =>
        {
            await sync.PullAsync(Repository, Session.CreateProgress(), ct);
            Session.SetFetched(Repository);
        }, canCancel: true);
    }

    [RelayCommand(CanExecute = nameof(CanSync))]
    private async Task PushAsync()
    {
        if (Session.Status?.Upstream is null)
        {
            await PublishAsync();
            return;
        }
        if (_ahead == 0) Session.Notify("No outgoing commits");
        else if (Session.Dialogs.Confirm("Push", $"Push {Commits(_ahead)} to {Session.Status.Upstream}?", "Push"))
            await Session.RunAsync("git push", "Push completed", ct => sync.PushAsync(Repository, Session.CreateProgress(), ct), canCancel: true);
    }

    private async Task PublishAsync()
    {
        IReadOnlyList<string> remotes;
        try
        {
            remotes = await sync.GetRemotesAsync(Repository);
        }
        catch (GitException ex)
        {
            Session.ShowError("Publish branch", ex);
            return;
        }
        if (remotes.Count == 0)
        {
            Session.Warn("This repository has no remote to publish to.");
            return;
        }
        var remote = remotes.Contains(DefaultRemote) ? DefaultRemote : remotes[0];
        if (Session.Dialogs.Confirm("Publish branch", $"Publish {Session.BranchName} to {remote}?", "Publish"))
            await Session.RunAsync($"git push -u {remote}", "Branch published",
                ct => sync.PublishBranchAsync(Repository, remote, Session.CreateProgress(), ct), canCancel: true);
    }

    [RelayCommand(CanExecute = nameof(CanCancel))]
    private void Cancel() => Session.Cancel();

    private static string Commits(int count) => count == 1 ? "1 commit" : $"{count} commits";
}
