namespace VersionSidekick.Infrastructure.Changes;

/// <summary>Operations on uncommitted changes using the installed Git.</summary>
public class ChangeService(GitRunner runner) : GitServiceBase(runner), IChangeService
{
    /// <summary>Windows allows about 32,000 characters. The rest is room for the program, its options and escaping.</summary>
    private const int MaxNamesLength = 20_000;

    public async Task<string> GetFileDiffAsync(string repository, FileChange file, bool staged, CancellationToken ct = default)
    {
        if (file.Kind == ChangeKind.Untracked)
        {
            // --no-index exits with 1 when the files differ, which is the normal case here.
            var result = await Runner.RunAsync(repository, [.. DiffCommand, "--no-index", "--", "/dev/null", file.Path], ct: ct);
            return result.ExitCode <= 1 ? result.Output : throw GitErrors.Create(result);
        }

        string[] cached = staged ? ["--cached"] : [];
        return await RunAsync(repository, [.. DiffCommand, .. cached, "--", .. Paths(file)], ct: ct);
    }

    public Task StageAsync(string repository, IReadOnlyList<FileChange> files, CancellationToken ct = default) =>
        RunOnFilesAsync(repository, ["add", "--all"], files, ct);

    public Task UnstageAsync(string repository, IReadOnlyList<FileChange> files, CancellationToken ct = default) =>
        RunOnFilesAsync(repository, ["reset", "--quiet"], files, ct);

    public async Task DiscardAsync(string repository, IReadOnlyList<FileChange> files, CancellationToken ct = default)
    {
        // Git lists another repository inside this one as a folder. Never delete that. Check first, so that nothing is discarded by halves.
        var untracked = files.Where(f => f.Kind == ChangeKind.Untracked).Select(f => f.Path).ToList();
        if (untracked.Find(p => p.EndsWith('/')) is { } inner)
            throw new GitException(GitErrorKind.Other, $"'{inner}' is a separate repository, so nothing was discarded.");

        // "git clean" cannot read file names from a file or standard input.
        foreach (var part in Split(untracked)) await RunAsync(repository, ["clean", "--force", "--quiet", "--", .. part], ct: ct);
        await RunOnFilesAsync(repository, ["restore"], [.. files.Where(f => f.Kind != ChangeKind.Untracked)], ct);
    }

    public Task CommitAsync(string repository, string message, bool amend = false, CancellationToken ct = default)
    {
        string[] amendOption = amend ? ["--amend"] : [];
        return RunAsync(repository, ["commit", .. amendOption, "--file=-"], input: message, ct: ct);
    }

    /// <summary>Splits file names into parts that fit on a Windows command line.</summary>
    private static IEnumerable<IReadOnlyList<string>> Split(IEnumerable<string> paths)
    {
        List<string> part = [];
        var length = 0;
        foreach (var path in paths)
        {
            if (length + path.Length > MaxNamesLength && part.Count > 0)
            {
                yield return part;
                part = [];
                length = 0;
            }
            part.Add(path);
            length += path.Length + 3; // A space and quotes.
        }
        if (part.Count > 0) yield return part;
    }
}
