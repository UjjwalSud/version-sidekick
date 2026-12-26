namespace VersionSidekick.Infrastructure.Branches;

/// <summary>Branch operations using the installed Git.</summary>
public class BranchService(GitRunner runner) : GitServiceBase(runner), IBranchService
{
    public async Task<IReadOnlyList<Branch>> GetBranchesAsync(string repository, CancellationToken ct = default) =>
        BranchParser.Parse(await RunAsync(repository, ["for-each-ref", BranchParser.Format, "refs/heads", "refs/remotes"], ct: ct));

    public Task CreateBranchAsync(string repository, string name, CancellationToken ct = default) =>
        RunAsync(repository, ["switch", "--create", name], ct: ct);

    public async Task SwitchBranchAsync(string repository, Branch branch, CancellationToken ct = default)
    {
        if (!branch.IsRemote)
        {
            await RunAsync(repository, ["switch", "--no-guess", branch.Name], ct: ct);
            return;
        }

        var (_, name) = await SplitRemoteAsync(repository, branch, ct);
        var local = await Runner.RunAsync(repository, ["show-ref", "--verify", "--quiet", $"refs/heads/{name}"], ct: ct);
        await RunAsync(repository, local.ExitCode == 0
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

    /// <summary>The full name cannot be confused with a tag or another branch.</summary>
    private static string FullName(Branch branch) => $"refs/{(branch.IsRemote ? "remotes" : "heads")}/{branch.Name}";

    /// <summary>Splits "origin/feature/a" into the remote and the branch. A remote's name may contain slashes too.</summary>
    private async Task<(string Remote, string Name)> SplitRemoteAsync(string repository, Branch branch, CancellationToken ct)
    {
        var remote = (await GetRemoteNamesAsync(repository, ct))
            .Where(r => branch.Name.StartsWith(r + "/", StringComparison.Ordinal)).MaxBy(r => r.Length)
            ?? throw new GitException(GitErrorKind.RemoteNotFound, $"The remote of '{branch.Name}' is no longer set up.");
        return (remote, branch.Name[(remote.Length + 1)..]);
    }
}
