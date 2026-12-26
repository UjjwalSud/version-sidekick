namespace MyGit.Infrastructure.Repositories;

/// <summary>Repository operations using the installed Git.</summary>
public class RepositoryService(GitRunner runner) : GitServiceBase(runner), IRepositoryService
{
    public async Task<string> OpenAsync(string path, CancellationToken ct = default) =>
        Path.GetFullPath((await RunAsync(path, ["rev-parse", "--show-toplevel"], ct: ct)).TrimEnd('\n'));

    public Task CloneAsync(string url, string directory, IProgress<string>? progress = null, CancellationToken ct = default) => throw Phase3();
    public Task InitAsync(string directory, CancellationToken ct = default) => throw Phase3();

    public async Task<string> GetVersionAsync(CancellationToken ct = default) =>
        (await RunAsync(Environment.CurrentDirectory, ["version"], ct: ct)).Trim();

    public Task<GitIdentity> GetIdentityAsync(string repository, CancellationToken ct = default) => throw Phase3();

    public async Task<RepositoryStatus> GetStatusAsync(string repository, CancellationToken ct = default)
    {
        var output = await RunAsync(repository, ["status", "--porcelain=v2", "--branch", "--untracked-files=all", "-z"], ct: ct);
        var merge = await Runner.RunAsync(repository, ["rev-parse", "--quiet", "--verify", "MERGE_HEAD"], ct: ct);
        return StatusParser.Parse(output, merge.ExitCode == 0);
    }
}
