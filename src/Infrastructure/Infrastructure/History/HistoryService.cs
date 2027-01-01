namespace VersionSidekick.Infrastructure.History;

/// <summary>Commit history using the installed Git.</summary>
public class HistoryService(GitRunner runner) : GitServiceBase(runner), IHistoryService
{
    /// <summary>A merge commit is compared with the branch it was merged into.</summary>
    private static readonly string[] ShowCommand = ["show", "--format=", "--no-show-signature", "--diff-merges=first-parent", .. DiffOptions];

    public async Task<IReadOnlyList<Commit>> GetCommitsAsync(string repository, int skip, int take, CancellationToken ct = default)
    {
        var result = await Runner.RunAsync(repository, CommitParser.LogCommand($"--skip={skip}", $"--max-count={take}"), ct: ct);
        if (result.ExitCode == 0) return CommitParser.Parse(result.Output);
        if (result.Error.Contains("does not have any commits yet")) return [];
        throw GitErrors.Create(result);
    }

    public async Task<IReadOnlyList<FileChange>> GetCommitFilesAsync(string repository, string commit, CancellationToken ct = default) =>
        FileChangeParser.Parse(await RunAsync(repository, [.. ShowCommand, "--name-status", "-z", commit], ct: ct));

    public Task<string> GetCommitFileDiffAsync(string repository, string commit, FileChange file, CancellationToken ct = default) =>
        ReadDiffAsync(repository, [.. ShowCommand, commit, "--", .. Paths(file)], ct);

    public async Task<ImageVersions> GetCommitImagesAsync(string repository, string commit, FileChange file, CancellationToken ct = default) => new(
        file.Kind == ChangeKind.Added ? null : await ReadImageAsync(repository, $"{commit}^:{file.OldPath ?? file.Path}", ct),
        file.Kind == ChangeKind.Deleted ? null : await ReadImageAsync(repository, $"{commit}:{file.Path}", ct));
}
