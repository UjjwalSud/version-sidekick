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
        var isNew = !await Task.Run(() => Directory.Exists(directory), ct);
        try
        {
            await RunAsync(Path.GetDirectoryName(directory)!, ["clone", "--progress", "--", url, directory], progress: progress, ct: ct);
        }
        catch (OperationCanceledException) when (isNew)
        {
            await Task.Run(() => DeletePartialCloneAsync(directory), CancellationToken.None);
            throw;
        }
    }

    public async Task InitAsync(string directory, CancellationToken ct = default)
    {
        try
        {
            await Task.Run(() => Directory.CreateDirectory(directory), ct);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new GitException(GitErrorKind.Other, $"The folder '{directory}' could not be created. {ex.Message}");
        }
        await RunAsync(directory, ["init"], ct: ct);
    }

    public Task<IReadOnlyList<string>> FindRepositoriesAsync(string folder, IProgress<string>? progress = null, CancellationToken ct = default) =>
        Task.Run(() => RepositoryFinder.Find(folder, progress, ct), ct);

    public async Task<string> GetVersionAsync(CancellationToken ct = default) =>
        (await RunAsync(Environment.CurrentDirectory, ["version"], ct: ct)).Trim();

    public async Task<GitIdentity> GetIdentityAsync(string repository, CancellationToken ct = default) =>
        new(await GetConfigAsync(repository, "user.name", ct), await GetConfigAsync(repository, "user.email", ct));

    public async Task<RepositoryStatus> GetStatusAsync(string repository, CancellationToken ct = default)
    {
        await CheckRepositoryAsync(repository, ct);
        var output = await RunAsync(repository, ["status", "--porcelain=v2", "--branch", "--untracked-files=all", "-z"], ct: ct);
        // A worktree has a Git folder of its own, inside the common one of its repository.
        var folders = (await RunAsync(repository, ["rev-parse", "--path-format=absolute", "--git-dir", "--git-common-dir"], ct: ct)).Split('\n');
        var (gitFolder, commonFolder) = (Path.GetFullPath(folders[0]), Path.GetFullPath(folders[1]));
        var isWorktree = !gitFolder.Equals(commonFolder, StringComparison.OrdinalIgnoreCase);
        var status = StatusParser.Parse(output, await Task.Run(() => FindPausedOperation(gitFolder), ct)) with
        {
            IsWorktree = isWorktree,
            Original = isWorktree && Path.GetFileName(commonFolder) == ".git" ? Path.GetDirectoryName(commonFolder) : null,
        };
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
