namespace VersionSidekick.Presentation.Sync;

/// <summary>The Incoming / outgoing document, and the fetch, pull and push commands.</summary>
public partial class SyncViewModel(RepositorySession session, ISyncService sync, IHistoryService history, DiffSettings settings)
    : DocumentViewModel(session, "Incoming / outgoing", "compare")
{
    private const string DefaultRemote = "origin";
    private const string NotFetched = "Not fetched in this session";
    private string? _repository;
    private int _behind, _ahead;
    private IReadOnlyList<Commit> _incoming = [], _outgoing = [];

    public CommitReviewViewModel Review { get; } = new(session, history, settings);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOutgoing))]
    public partial bool IsIncoming { get; set; } = true;

    public bool IsOutgoing
    {
        get => !IsIncoming;
        set => IsIncoming = !value;
    }

    [ObservableProperty] public partial string IncomingText { get; private set; } = "Incoming (0)";
    [ObservableProperty] public partial string OutgoingText { get; private set; } = "Outgoing (0)";
    [ObservableProperty] public partial string PullText { get; private set; } = "Pull";
    [ObservableProperty] public partial string PushText { get; private set; } = "Push";
    [ObservableProperty] public partial string StatusText { get; private set; } = "";
    [ObservableProperty] public partial string CountsText { get; private set; } = "";
    [ObservableProperty] public partial string LastFetched { get; private set; } = NotFetched;

    protected override IEnumerable<IRelayCommand> Commands => [FetchCommand, PullCommand, PushCommand, CancelCommand];

    /// <summary>Only a branch with commits can be exchanged with a remote.</summary>
    private bool CanSync => IsReady && Session.Status is { Branch: not null, HeadCommit: not null };

    private bool CanCancel => Session.CanCancel;

    public override async Task LoadAsync(RepositoryStatus status)
    {
        if (_repository != Repository) LastFetched = NotFetched;
        _repository = Repository;
        var published = status.Upstream is not null;
        _incoming = published ? await sync.GetSyncCommitsAsync(Repository, SyncDirection.Incoming) : [];
        _outgoing = published ? await sync.GetSyncCommitsAsync(Repository, SyncDirection.Outgoing) : [];
        (_behind, _ahead) = (status.Behind, status.Ahead);
        int behind = _behind, ahead = _ahead;

        IncomingText = $"Incoming ({behind})";
        OutgoingText = $"Outgoing ({ahead})";
        PullText = behind > 0 ? $"Pull ({behind})" : "Pull";
        PushText = !published && status.Branch is not null ? "Publish" : ahead > 0 ? $"Push ({ahead})" : "Push";
        CountsText = $"↓ {behind} incoming   ↑ {ahead} outgoing";
        StatusText = status.Branch is null ? "No branch is checked out. Switch to a branch, or create one, to pull and push."
            : status.HeadCommit is null ? $"{Session.BranchName} has no commits yet."
            : !published ? $"{Session.BranchName} is not published yet. Publish it to compare with the remote."
            : behind + ahead == 0 ? $"{Session.BranchName} is up to date with {status.Upstream}."
            : $"{Session.BranchName} is {behind} behind and {ahead} ahead of {status.Upstream}.";
        ShowCommits();
    }

    partial void OnIsIncomingChanged(bool value) => ShowCommits();

    private void ShowCommits() => Review.SetCommits(IsIncoming ? _incoming : _outgoing);

    [RelayCommand(CanExecute = nameof(IsReady))]
    private async Task FetchAsync()
    {
        if (await Session.RunAsync("git fetch", "Fetch completed. Working files unchanged.", ct => sync.FetchAsync(Repository, Session.CreateProgress(), ct), canCancel: true))
            LastFetched = $"Last fetched {DateTime.Now:HH:mm}";
    }

    [RelayCommand(CanExecute = nameof(CanSync))]
    private async Task PullAsync()
    {
        if (_behind > 0 && !Session.Dialogs.Confirm("Pull", $"Pull {Commits(_behind)} into {Session.BranchName}?", "Pull")) return;
        if (await Session.RunAsync("git pull", "Pull completed", ct => sync.PullAsync(Repository, Session.CreateProgress(), ct), canCancel: true))
            LastFetched = $"Last fetched {DateTime.Now:HH:mm}";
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
        var remotes = await sync.GetRemotesAsync(Repository);
        if (remotes.Count == 0)
        {
            Session.Notify("This repository has no remote to publish to.");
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
