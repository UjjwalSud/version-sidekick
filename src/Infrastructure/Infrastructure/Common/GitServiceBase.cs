using VersionSidekick.Infrastructure.Repositories;

namespace VersionSidekick.Infrastructure.Common;

/// <summary>Shared by the live services: runs Git and turns failures into <see cref="GitException"/>.</summary>
public abstract class GitServiceBase(GitRunner runner)
{
    /// <summary>Fixes the output format, whatever the user's own diff settings are.</summary>
    protected static readonly string[] DiffOptions = ["--no-color", "--no-ext-diff", "--src-prefix=a/", "--dst-prefix=b/", "-M"];
    protected static readonly string[] DiffCommand = ["diff", .. DiffOptions];

    /// <summary>The commits of the current branch that are on no remote branch, as of the last fetch.</summary>
    protected static readonly string[] UnpublishedRange = ["HEAD", "--not", "--remotes"];

    protected GitRunner Runner { get; } = runner;

    protected async Task<string> RunAsync(string repository, IReadOnlyCollection<string> arguments, string? input = null,
        IProgress<string>? progress = null, CancellationToken ct = default)
    {
        var result = await Runner.RunAsync(repository, arguments, input, progress, ct: ct);
        return result.ExitCode == 0 ? result.Output : throw GitErrors.Create(result);
    }

    /// <summary>Reads a comparison. A very long one is cut off after <see cref="DiffLimits.MaxText"/>.</summary>
    protected async Task<string> ReadDiffAsync(string repository, IReadOnlyCollection<string> arguments, CancellationToken ct)
    {
        var result = await Runner.RunAsync(repository, arguments, maxLength: DiffLimits.MaxText, ct: ct);
        return result.ExitCode == 0 ? result.Output : throw GitErrors.Create(result);
    }

    /// <summary>Reads a file as it would be checked out, also when Git LFS keeps it elsewhere. The name is one that Git knows, such as "HEAD:a.png".</summary>
    protected async Task<byte[]> ReadImageAsync(string repository, string name, CancellationToken ct)
    {
        var (exitCode, output, error) = await Runner.RunForBytesAsync(repository, ["cat-file", "--filters", name], DiffLimits.MaxImage, ct);
        return exitCode == 0 ? output ?? ImageVersions.TooLarge : throw GitErrors.Create(new GitResult(exitCode, "", error));
    }

    /// <summary>Passes file names through standard input, because long lists exceed the Windows command-line limit.</summary>
    protected async Task RunOnFilesAsync(string repository, string[] command, IReadOnlyList<FileChange> files, CancellationToken ct)
    {
        // With an empty list, Git would act on every file.
        if (files.Count == 0) return;
        await RunAsync(repository, [.. command, "--pathspec-from-file=-", "--pathspec-file-nul"],
            input: string.Join('\0', files.SelectMany(Paths)), ct: ct);
    }

    /// <summary>Fails if the folder is no longer a repository. Git would use a repository further up instead.</summary>
    protected static Task CheckRepositoryAsync(string folder, CancellationToken ct) => Task.Run(() =>
    {
        if (Directory.Exists(folder) && !RepositoryFinder.IsRepository(folder))
            throw new GitException(GitErrorKind.NotARepository, $"The folder '{folder}' is not a Git repository.");
    }, ct);

    protected static string[] Paths(FileChange file) => file.OldPath is null ? [file.Path] : [file.OldPath, file.Path];

    /// <summary>Reads one Git setting, or null if it is not set.</summary>
    protected async Task<string?> GetConfigAsync(string repository, string name, CancellationToken ct)
    {
        var result = await Runner.RunAsync(repository, ["config", "--get", name], ct: ct);
        var value = result.Output.Trim();
        return result.ExitCode == 0 && value.Length > 0 ? value : null;
    }

    protected async Task<IReadOnlyList<string>> GetRemoteNamesAsync(string repository, CancellationToken ct) =>
        (await RunAsync(repository, ["remote"], ct: ct)).Split('\n', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>The full name cannot be confused with a tag or another branch.</summary>
    protected static string FullName(Branch branch) => $"refs/{(branch.IsRemote ? "remotes" : "heads")}/{branch.Name}";

    /// <summary>Whether there is a local branch of that name.</summary>
    protected async Task<bool> HasBranchAsync(string repository, string name, CancellationToken ct) =>
        (await Runner.RunAsync(repository, ["show-ref", "--verify", "--quiet", $"refs/heads/{name}"], ct: ct)).ExitCode == 0;

    /// <summary>Splits "origin/feature/a" into the remote and the branch. A remote's name may contain slashes too.</summary>
    protected async Task<(string Remote, string Name)> SplitRemoteAsync(string repository, Branch branch, CancellationToken ct)
    {
        var remote = (await GetRemoteNamesAsync(repository, ct))
            .Where(r => branch.Name.StartsWith(r + "/", StringComparison.Ordinal)).MaxBy(r => r.Length)
            ?? throw new GitException(GitErrorKind.RemoteNotFound, $"The remote of '{branch.Name}' is no longer set up.");
        return (remote, branch.Name[(remote.Length + 1)..]);
    }
}
