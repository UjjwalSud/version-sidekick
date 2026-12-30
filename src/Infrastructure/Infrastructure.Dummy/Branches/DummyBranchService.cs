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
                    upstream is null ? 0 : b.MissingFrom(upstream).Count, upstream?.MissingFrom(b).Count ?? 0, b.Commits[0].Info.Hash, Store.FindFolder(repo, b));
            }),
            .. repo.Remotes.Select(b => new Branch(b.Name, true, false, null, 0, 0, b.Commits[0].Info.Hash)),
        ];
    }

    public async Task CreateBranchAsync(string repository, string name, Branch? start = null, bool checkout = true, CancellationToken ct = default)
    {
        await LocalAsync(ct);
        var repo = Find(repository);
        var branch = AddBranch(repo, name, start);
        if (checkout) repo.Current = branch;
    }

    public async Task SwitchBranchAsync(string repository, Branch branch, CancellationToken ct = default)
    {
        await LocalAsync(ct);
        var repo = Find(repository);
        var target = GetLocalBranch(repo, branch);
        if (target.ClashesWithChanges && repo.Files.Count > 0)
            throw new GitException(GitErrorKind.WouldOverwriteChanges,
                "error: Your local changes to the following files would be overwritten by checkout:\n" + string.Join('\n', repo.Files.Select(f => "\t" + f.Change.Path)));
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
        if (Store.FindFolder(repo, target) is { } folder)
            throw new GitException(GitErrorKind.BranchInUse, $"error: cannot delete branch '{branch.Name}' used by worktree at '{folder}'");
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
}
