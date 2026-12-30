namespace VersionSidekick.Infrastructure.Dummy.Worktrees;

/// <summary>Worktrees of the in-memory sample repositories. Nothing is created on disk.</summary>
public class DummyWorktreeService(SampleStore store) : DummyServiceBase(store), IWorktreeService
{
    public async Task<FolderCheck> CheckFolderAsync(string folder, CancellationToken ct = default)
    {
        await LocalAsync(ct);
        if (!Path.IsPathFullyQualified(folder)) return new(FolderProblem.NotValid);
        if (Store.GetFolders().Contains(folder, StringComparer.OrdinalIgnoreCase)) return new(FolderProblem.NotEmpty);
        var repository = Store.GetFolders().FirstOrDefault(f => folder.StartsWith(f + '\\', StringComparison.OrdinalIgnoreCase));
        return new(repository is null ? FolderProblem.None : FolderProblem.InsideRepository, repository);
    }

    public async Task AddNewBranchAsync(string repository, string folder, string name, Branch? start, CancellationToken ct = default)
    {
        await LocalAsync(ct);
        Add(repository, folder, repo => AddBranch(repo, name, start));
    }

    public async Task AddAsync(string repository, string folder, Branch branch, CancellationToken ct = default)
    {
        await LocalAsync(ct);
        Add(repository, folder, repo => GetLocalBranch(repo, branch));
    }

    public async Task CheckRemoveAsync(string folder, CancellationToken ct = default)
    {
        await LocalAsync(ct);
        if (Find(folder).Files.Count > 0) throw new GitException(GitErrorKind.UncommittedChanges, $"'{folder}' has uncommitted changes or new files. Nothing was removed.");
    }

    public async Task RemoveAsync(string original, string folder, CancellationToken ct = default)
    {
        await CheckRemoveAsync(folder, ct);
        Store.Remove(folder);
    }

    private void Add(string repository, string folder, Func<SampleRepository, SampleBranch> getBranch)
    {
        var repo = Find(repository);
        if (Store.GetFolders().Contains(folder, StringComparer.OrdinalIgnoreCase)) throw new GitException(GitErrorKind.Other, $"fatal: '{folder}' already exists");
        Store.TryAdd(folder, repo.CreateWorktree(getBranch(repo), repo.Original ?? repository));
    }
}
