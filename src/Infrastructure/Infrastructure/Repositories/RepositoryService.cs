using System.Globalization;

namespace VersionSidekick.Infrastructure.Repositories;

/// <summary>Repository operations using the installed Git.</summary>
public class RepositoryService(GitRunner runner) : GitServiceBase(runner), IRepositoryService
{
    private static readonly TimeSpan CleanUpWait = TimeSpan.FromMilliseconds(200);

    public async Task<string> OpenAsync(string path, CancellationToken ct = default)
    {
        GitVersion.Check(await GetVersionAsync(ct));
        return Path.GetFullPath((await RunAsync(path, ["rev-parse", "--show-toplevel"], ct: ct)).TrimEnd('\n'));
    }

    public async Task CloneAsync(string url, string directory, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        var isNew = !Directory.Exists(directory);
        try
        {
            await RunAsync(Path.GetDirectoryName(directory)!, ["clone", "--progress", "--", url, directory], progress: progress, ct: ct);
        }
        catch (OperationCanceledException) when (isNew)
        {
            await DeletePartialCloneAsync(directory);
            throw;
        }
    }

    public Task InitAsync(string directory, CancellationToken ct = default)
    {
        Directory.CreateDirectory(directory);
        return RunAsync(directory, ["init"], ct: ct);
    }

    public Task<IReadOnlyList<string>> FindRepositoriesAsync(string folder, IProgress<string>? progress = null, CancellationToken ct = default) =>
        throw new GitException(GitErrorKind.Other, "Finding repositories is not available with live Git yet.");

    public async Task<string> GetVersionAsync(CancellationToken ct = default) =>
        (await RunAsync(Environment.CurrentDirectory, ["version"], ct: ct)).Trim();

    public async Task<GitIdentity> GetIdentityAsync(string repository, CancellationToken ct = default) =>
        new(await GetConfigAsync(repository, "user.name", ct), await GetConfigAsync(repository, "user.email", ct));

    public async Task<RepositoryStatus> GetStatusAsync(string repository, CancellationToken ct = default)
    {
        var output = await RunAsync(repository, ["status", "--porcelain=v2", "--branch", "--untracked-files=all", "-z"], ct: ct);
        var gitFolder = (await RunAsync(repository, ["rev-parse", "--absolute-git-dir"], ct: ct)).TrimEnd('\n');
        var status = StatusParser.Parse(output, FindPausedOperation(gitFolder));
        return status is { Upstream: null, Branch: not null, HeadCommit: not null }
            ? status with { Ahead = await CountUnpublishedAsync(repository, ct) }
            : status;
    }

    private async Task<int> CountUnpublishedAsync(string repository, CancellationToken ct) =>
        (await GetRemoteNamesAsync(repository, ct)).Count == 0 ? 0
            : int.Parse(await RunAsync(repository, ["rev-list", "--count", .. UnpublishedRange], ct: ct), CultureInfo.InvariantCulture);

    private static PausedOperation FindPausedOperation(string gitFolder)
    {
        // A rebase also leaves the marks of a cherry-pick, so it must be checked first.
        if (Directory.Exists(Path.Combine(gitFolder, "rebase-merge")) || Directory.Exists(Path.Combine(gitFolder, "rebase-apply"))) return PausedOperation.Rebase;
        if (File.Exists(Path.Combine(gitFolder, "MERGE_HEAD"))) return PausedOperation.Merge;
        if (File.Exists(Path.Combine(gitFolder, "CHERRY_PICK_HEAD"))) return PausedOperation.CherryPick;
        return File.Exists(Path.Combine(gitFolder, "REVERT_HEAD")) ? PausedOperation.Revert : PausedOperation.None;
    }

    /// <summary>Removes what a cancelled clone left behind. Only called when the clone created the folder.</summary>
    private static async Task DeletePartialCloneAsync(string directory)
    {
        for (var attempt = 0; attempt < 10 && Directory.Exists(directory); attempt++)
        {
            try
            {
                // Git marks its files read-only, which blocks deletion on Windows.
                foreach (var file in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)) File.SetAttributes(file, FileAttributes.Normal);
                Directory.Delete(directory, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                await Task.Delay(CleanUpWait); // The stopped Git process is still releasing its files.
            }
        }
    }
}
