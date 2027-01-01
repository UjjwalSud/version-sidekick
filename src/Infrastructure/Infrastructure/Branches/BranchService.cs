namespace VersionSidekick.Infrastructure.Branches;

/// <summary>Branch operations using the installed Git.</summary>
public class BranchService(GitRunner runner) : GitServiceBase(runner), IBranchService
{
    public async Task<IReadOnlyList<Branch>> GetBranchesAsync(string repository, CancellationToken ct = default)
    {
        var branches = BranchParser.Parse(await RunAsync(repository, ["for-each-ref", BranchParser.Format, "refs/heads", "refs/remotes"], ct: ct));
        return await Task.Run<IReadOnlyList<Branch>>(() => [.. branches.Select(b => IsBare(b.Folder) ? b with { Folder = null } : b)], ct);

        // Git also names the folder of a bare repository, although no branch is checked out there.
        static bool IsBare(string? folder) => Directory.Exists(folder) && !Path.Exists(Path.Combine(folder, ".git"));
    }

    public Task CreateBranchAsync(string repository, string name, Branch? start = null, bool checkout = true, CancellationToken ct = default) =>
        RunAsync(repository, (checkout, start) switch
        {
            // Without a start, this also works before the first commit.
            (true, null) => ["switch", "--create", name],
            (true, _) => ["switch", "--create", name, "--no-track", FullName(start)],
            _ => ["branch", "--no-track", "--", name, start is null ? "HEAD" : FullName(start)],
        }, ct: ct);

    public async Task SwitchBranchAsync(string repository, Branch branch, CancellationToken ct = default)
    {
        if (!branch.IsRemote)
        {
            await RunAsync(repository, ["switch", "--no-guess", branch.Name], ct: ct);
            return;
        }

        var (_, name) = await SplitRemoteAsync(repository, branch, ct);
        await RunAsync(repository, await HasBranchAsync(repository, name, ct)
            ? ["switch", "--no-guess", name]
            : ["switch", "--create", name, "--track", FullName(branch)], ct: ct);
    }

    public async Task DeleteBranchAsync(string repository, Branch branch, bool force = false, CancellationToken ct = default)
    {
        if (!branch.IsRemote)
        {
            await RunAsync(repository, ["branch", force ? "-D" : "-d", "--", branch.Name], ct: ct);
            return;
        }
        var (remote, name) = await SplitRemoteAsync(repository, branch, ct);
        await RunAsync(repository, ["push", remote, "--delete", $"refs/heads/{name}"], ct: ct);
    }

    public Task MergeAsync(string repository, Branch branch, CancellationToken ct = default) =>
        RunAsync(repository, ["merge", "--no-edit", FullName(branch)], ct: ct);
}
