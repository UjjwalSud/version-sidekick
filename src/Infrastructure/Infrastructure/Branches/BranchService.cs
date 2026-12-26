namespace MyGit.Infrastructure.Branches;

/// <summary>Branch operations using the installed Git.</summary>
public class BranchService(GitRunner runner) : GitServiceBase(runner), IBranchService
{
    public async Task<IReadOnlyList<Branch>> GetBranchesAsync(string repository, CancellationToken ct = default) =>
        BranchParser.Parse(await RunAsync(repository, ["for-each-ref", BranchParser.Format, "refs/heads", "refs/remotes"], ct: ct));

    public Task CreateBranchAsync(string repository, string name, CancellationToken ct = default) => throw Phase3();
    public Task SwitchBranchAsync(string repository, Branch branch, CancellationToken ct = default) => throw Phase3();
    public Task DeleteBranchAsync(string repository, Branch branch, bool force = false, CancellationToken ct = default) => throw Phase3();
    public Task MergeAsync(string repository, Branch branch, CancellationToken ct = default) => throw Phase3();
}
