namespace VersionSidekick.Presentation.History;

/// <summary>The History document. Loads more commits as the user scrolls.</summary>
public partial class HistoryViewModel : DocumentViewModel
{
    private const int PageSize = 100;
    private readonly IHistoryService _history;
    private bool _hasMore;

    public HistoryViewModel(RepositorySession session, IHistoryService history, DiffSettings settings) : base(session, "History", "history")
    {
        _history = history;
        Review = new CommitReviewViewModel(session, history, settings) { LoadMoreCommand = LoadMoreCommand };
    }

    public CommitReviewViewModel Review { get; }

    [ObservableProperty] public partial string CountText { get; private set; } = "";

    public override async Task LoadAsync(RepositoryStatus status)
    {
        var commits = await _history.GetCommitsAsync(Repository, 0, PageSize);
        if (Review.SetCommits(commits, isPaged: true)) UpdateCount(commits.Count);
    }

    [RelayCommand]
    private async Task LoadMoreAsync()
    {
        if (!_hasMore || !IsReady) return;
        var list = Review.Commits;
        try
        {
            var commits = await _history.GetCommitsAsync(Repository, list.Count, PageSize);
            if (list != Review.Commits) return; // Reloaded meanwhile.
            foreach (var commit in commits) list.Add(new CommitViewModel(commit));
            UpdateCount(commits.Count);
        }
        catch (GitException ex)
        {
            Session.ShowError(ex);
        }
    }

    private void UpdateCount(int loaded)
    {
        _hasMore = loaded == PageSize;
        CountText = $"{Review.Commits.Count}{(_hasMore ? "+" : "")} commits";
    }
}
