namespace MyGit.Infrastructure.History;

/// <summary>Commit history using the installed Git.</summary>
public class HistoryService(GitRunner runner) : GitServiceBase(runner), IHistoryService
{
    public async Task<IReadOnlyList<Commit>> GetCommitsAsync(string repository, int skip, int take, CancellationToken ct = default)
    {
        var result = await Runner.RunAsync(repository, CommitParser.LogCommand($"--skip={skip}", $"--max-count={take}"), ct: ct);
        if (result.ExitCode == 0) return CommitParser.Parse(result.Output);
        if (result.Error.Contains("does not have any commits yet")) return [];
        throw GitErrors.Create(result);
    }

    public Task<IReadOnlyList<FileChange>> GetCommitFilesAsync(string repository, string commit, CancellationToken ct = default) => throw Phase3();
    public Task<string> GetCommitFileDiffAsync(string repository, string commit, FileChange file, CancellationToken ct = default) => throw Phase3();
}
