namespace MyGit.Infrastructure.Changes;

/// <summary>Operations on uncommitted changes using the installed Git.</summary>
public class ChangeService(GitRunner runner) : GitServiceBase(runner), IChangeService
{
    public async Task<string> GetFileDiffAsync(string repository, FileChange file, bool staged, CancellationToken ct = default)
    {
        if (file.Kind == ChangeKind.Untracked)
        {
            // --no-index exits with 1 when the files differ, which is the normal case here.
            var result = await Runner.RunAsync(repository, [.. DiffCommand, "--no-index", "--", "/dev/null", file.Path], ct: ct);
            return result.ExitCode <= 1 ? result.Output : throw GitErrors.Create(result);
        }

        string[] cached = staged ? ["--cached"] : [];
        return await RunAsync(repository, [.. DiffCommand, "-M", .. cached, "--", .. Paths(file)], ct: ct);
    }

    public Task StageAsync(string repository, IReadOnlyList<FileChange> files, CancellationToken ct = default) =>
        RunOnFilesAsync(repository, ["add", "--all"], files, ct);

    public Task UnstageAsync(string repository, IReadOnlyList<FileChange> files, CancellationToken ct = default) =>
        RunOnFilesAsync(repository, ["reset", "--quiet"], files, ct);

    public Task DiscardAsync(string repository, IReadOnlyList<FileChange> files, CancellationToken ct = default) => throw Phase3();

    public Task CommitAsync(string repository, string message, bool amend = false, CancellationToken ct = default)
    {
        string[] amendOption = amend ? ["--amend"] : [];
        return RunAsync(repository, ["commit", .. amendOption, "--file=-"], input: message, ct: ct);
    }
}
