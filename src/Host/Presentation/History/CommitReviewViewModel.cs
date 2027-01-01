using System.Collections.ObjectModel;

namespace VersionSidekick.Presentation.History;

/// <summary>A list of commits, the files of the selected commit, and the comparison of the selected file.</summary>
public partial class CommitReviewViewModel(RepositorySession session, IHistoryService history, DiffSettings settings) : ObservableObject
{
    private CancellationTokenSource? _loading;
    private string? _repository;
    private HashSet<string> _unpushed = [];

    public DiffViewModel Diff { get; } = new(session, settings);

    /// <summary>Runs when the end of the commit list is reached.</summary>
    public IRelayCommand? LoadMoreCommand { get; init; }

    [ObservableProperty] public partial ObservableCollection<CommitViewModel> Commits { get; private set; } = [];
    [ObservableProperty] public partial CommitViewModel? SelectedCommit { get; set; }
    [ObservableProperty] public partial IReadOnlyList<FileChangeViewModel> Files { get; private set; } = [];
    [ObservableProperty] public partial FileChangeViewModel? SelectedFile { get; set; }
    [ObservableProperty] public partial bool IsEmpty { get; private set; }

    /// <summary>Whether the list has room for the arrows of unpushed commits.</summary>
    [ObservableProperty] public partial bool HasUnpushed { get; private set; }

    /// <summary>Replaces the commits, keeping the selected commit when it is still there. Returns false if nothing changed.</summary>
    public bool SetCommits(IReadOnlyList<Commit> commits, bool isPaged = false)
    {
        // Keep the list, with the user's place in it, when it already starts with these commits.
        var isSame = _repository == session.Repository && commits.Count > 0 && Commits.Count >= commits.Count && commits.Select(c => c.Hash).SequenceEqual(Commits.Take(commits.Count).Select(c => c.Hash));
        if (isSame && (isPaged || Commits.Count == commits.Count)) return false;
        _repository = session.Repository;
        var selected = SelectedCommit?.Hash;
        Commits = [.. commits.Select(Create)];
        IsEmpty = Commits.Count == 0;
        SelectedCommit = Commits.FirstOrDefault(c => c.Hash == selected) ?? Commits.FirstOrDefault();
        return true;
    }

    public void AddCommits(IReadOnlyList<Commit> commits)
    {
        foreach (var commit in commits) Commits.Add(Create(commit));
    }

    /// <summary>Marks the commits that are not pushed yet, and unmarks all others.</summary>
    public void SetUnpushed(IEnumerable<Commit> commits)
    {
        _unpushed = [.. commits.Select(c => c.Hash)];
        HasUnpushed = _unpushed.Count > 0;
        foreach (var commit in Commits) commit.IsUnpushed = _unpushed.Contains(commit.Hash);
    }

    private CommitViewModel Create(Commit commit) => new(commit) { IsUnpushed = _unpushed.Contains(commit.Hash) };

    partial void OnSelectedCommitChanged(CommitViewModel? value) => _ = LoadFilesAsync(value);

    partial void OnSelectedFileChanged(FileChangeViewModel? value)
    {
        if (value is null || SelectedCommit is not { } commit || session.Repository is not { } repository) return;
        _ = Diff.ShowFileAsync(value.Change, "Parent commit", commit.ShortHash,
            ct => history.GetCommitFileDiffAsync(repository, commit.Hash, value.Change, ct),
            ct => history.GetCommitImagesAsync(repository, commit.Hash, value.Change, ct));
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
        catch (Exception ex)
        {
            session.ShowError($"Show commit {commit.ShortHash}", ex);
        }
    }
}
