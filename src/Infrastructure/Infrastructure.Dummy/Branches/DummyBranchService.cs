namespace VersionSidekick.Infrastructure.Dummy.Branches;

/// <summary>Branch operations on the in-memory sample repositories.</summary>
public class DummyBranchService(SampleStore store) : DummyServiceBase(store), IBranchService
{
    public async Task<IReadOnlyList<Branch>> GetBranchesAsync(string repository, CancellationToken ct = default)
    {
        await LocalAsync(ct);
        var repo = Find(repository);
        return
        [
            .. repo.Locals.Where(b => b.Commits.Count > 0).Select(b =>
            {
                var upstream = repo.Remotes.Find(r => r.Name == b.Upstream);
                return new Branch(b.Name, false, b == repo.Current, b.Upstream,
                    upstream is null ? 0 : b.MissingFrom(upstream).Count, upstream?.MissingFrom(b).Count ?? 0, b.Commits[0].Info.Hash);
            }),
            .. repo.Remotes.Select(b => new Branch(b.Name, true, false, null, 0, 0, b.Commits[0].Info.Hash)),
        ];
    }

    public async Task CreateBranchAsync(string repository, string name, CancellationToken ct = default)
    {
        await LocalAsync(ct);
        var repo = Find(repository);
        if (name.Length == 0 || name.Contains(' ')) throw new GitException(GitErrorKind.Other, $"fatal: '{name}' is not a valid branch name");
        if (repo.Locals.Exists(b => b.Name == name)) throw new GitException(GitErrorKind.Other, $"fatal: a branch named '{name}' already exists");
        repo.Current = new SampleBranch(name, repo.Current.Commits);
        repo.Locals.Add(repo.Current);
    }

    public async Task SwitchBranchAsync(string repository, Branch branch, CancellationToken ct = default)
    {
        await LocalAsync(ct);
        var repo = Find(repository);
        var source = FindBranch(repo, branch);
        var name = branch.IsRemote ? BranchNameHelper.WithoutRemote(branch.Name) : branch.Name;
        var target = repo.Locals.Find(b => b.Name == name);
        if (target is { ClashesWithChanges: true } && repo.Files.Count > 0)
            throw new GitException(GitErrorKind.WouldOverwriteChanges,
                "error: Your local changes to the following files would be overwritten by checkout:\n" + string.Join('\n', repo.Files.Select(f => "\t" + f.Change.Path)));

        if (target is null) repo.Locals.Add(target = new SampleBranch(name, source.Commits, branch.Name));
        repo.Current = target;
    }

    public async Task DeleteBranchAsync(string repository, Branch branch, bool force = false, CancellationToken ct = default)
    {
        await LocalAsync(ct);
        var repo = Find(repository);
        var target = FindBranch(repo, branch);
        if (branch.IsRemote)
        {
            if (repo.RemoteError is not null) throw repo.RemoteError;
            repo.Remotes.Remove(target);
            return;
        }
        if (target == repo.Current) throw new GitException(GitErrorKind.Other, $"error: cannot delete branch '{branch.Name}' used by worktree");
        if (!force && target.MissingFrom(repo.Current).Count > 0)
            throw new GitException(GitErrorKind.BranchNotMerged, $"error: the branch '{branch.Name}' is not fully merged");
        repo.Locals.Remove(target);
    }

    public async Task MergeAsync(string repository, Branch branch, CancellationToken ct = default)
    {
        await LocalAsync(ct);
        var repo = Find(repository);
        Merge(repo, FindBranch(repo, branch));
    }

    private static SampleBranch FindBranch(SampleRepository repo, Branch branch) =>
        (branch.IsRemote ? repo.Remotes : repo.Locals).Find(b => b.Name == branch.Name)
        ?? throw new GitException(GitErrorKind.Other, $"error: branch '{branch.Name}' not found");
}
