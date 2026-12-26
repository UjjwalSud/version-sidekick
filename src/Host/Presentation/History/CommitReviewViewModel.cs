using System.Collections.ObjectModel;

namespace MyGit.Presentation.History;

/// <summary>A list of commits, the files of the selected commit, and the comparison of the selected file.</summary>
public partial class CommitReviewViewModel(RepositorySession session, IHistoryService history, DiffSettings settings) : ObservableObject
{
    private CancellationTokenSource? _loading;

    public DiffViewModel Diff { get; } = new(session, settings);

    /// <summary>Runs when the end of the commit list is reached.</summary>
    public IRelayCommand? LoadMoreCommand { get; init; }

    [ObservableProperty] public partial ObservableCollection<CommitViewModel> Commits { get; private set; } = [];
    [ObservableProperty] public partial CommitViewModel? SelectedCommit { get; set; }
    [ObservableProperty] public partial IReadOnlyList<FileChangeViewModel> Files { get; private set; } = [];
    [ObservableProperty] public partial FileChangeViewModel? SelectedFile { get; set; }
    [ObservableProperty] public partial bool IsEmpty { get; private set; }

    /// <summary>Replaces the commits, keeping the selected commit when it is still there.</summary>
    public void SetCommits(IEnumerable<Commit> commits)
    {
        var selected = SelectedCommit?.Hash;
        Commits = [.. commits.Select(c => new CommitViewModel(c))];
        IsEmpty = Commits.Count == 0;
        SelectedCommit = Commits.FirstOrDefault(c => c.Hash == selected) ?? Commits.FirstOrDefault();
    }

    partial void OnSelectedCommitChanged(CommitViewModel? value) => _ = LoadFilesAsync(value);

    partial void OnSelectedFileChanged(FileChangeViewModel? value)
    {
        if (value is null || SelectedCommit is not { } commit || session.Repository is not { } repository) return;
        _ = Diff.ShowFileAsync(value.Change, "Parent commit", commit.ShortHash,
            ct => history.GetCommitFileDiffAsync(repository, commit.Hash, value.Change, ct));
    }

    private async Task LoadFilesAsync(CommitViewModel? commit)
    {
        _loading?.Cancel();
        var current = _loading = new CancellationTokenSource();
        var selected = SelectedFile?.Path;
        if (commit is null || session.Repository is not { } repository)
        {
            Files = [];
            Diff.Clear();
            return;
        }
        try
        {
            var files = await history.GetCommitFilesAsync(repository, commit.Hash, current.Token);
            if (current.IsCancellationRequested) return;
            Files = [.. files.Select(f => new FileChangeViewModel(f, session))];
            SelectedFile = Files.FirstOrDefault(f => f.Path == selected) ?? Files.FirstOrDefault();
            if (SelectedFile is null) Diff.Clear();
        }
        catch (OperationCanceledException)
        {
        }
        catch (GitException ex)
        {
            session.ShowError(ex);
        }
    }
}
