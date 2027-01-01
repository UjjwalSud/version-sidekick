using VersionSidekick.Infrastructure.Repositories;

namespace VersionSidekick.Infrastructure.Worktrees;

/// <summary>Worktrees using the installed Git.</summary>
public class WorktreeService(GitRunner runner, IRepositoryService repositories) : GitServiceBase(runner), IWorktreeService
{
    /// <summary>A virus scanner or a status check may hold a file for a moment.</summary>
    private const int Attempts = 5;
    private static readonly TimeSpan AttemptWait = TimeSpan.FromMilliseconds(200);

    public Task<FolderCheck> CheckFolderAsync(string folder, CancellationToken ct = default) => Task.Run(() => CheckFolder(folder), ct);

    public Task AddNewBranchAsync(string repository, string folder, string name, Branch? start, CancellationToken ct = default) =>
        AddNewBranchAsync(repository, folder, name, "--no-track", start is null ? "HEAD" : FullName(start), ct);

    public async Task AddAsync(string repository, string folder, Branch branch, CancellationToken ct = default)
    {
        var name = branch.IsRemote ? (await SplitRemoteAsync(repository, branch, ct)).Name : branch.Name;
        if (!branch.IsRemote || await HasBranchAsync(repository, name, ct)) await RunAsync(repository, ["worktree", "add", "--quiet", folder, name], ct: ct);
        else await AddNewBranchAsync(repository, folder, name, "--track", FullName(branch), ct);
    }

    public async Task CheckRemoveAsync(string folder, CancellationToken ct = default)
    {
        var status = await repositories.GetStatusAsync(folder, ct);
        if (status.Staged.Count + status.Unstaged.Count + status.Conflicted.Count > 0)
            throw new GitException(GitErrorKind.UncommittedChanges, $"'{folder}' has uncommitted changes or new files. Nothing was removed.");
        if (status.Branch is null)
            throw new GitException(GitErrorKind.NoBranch, $"No branch is checked out in '{folder}', so its commits could be lost. Nothing was removed.");
        await Task.Run(() => CheckNotInUseAsync(folder), ct);
    }

    public async Task RemoveAsync(string original, string folder, CancellationToken ct = default)
    {
        await CheckRemoveAsync(folder, ct);
        // Folders such as node_modules often have longer paths than Windows allows by default, and Git would stop halfway.
        await RunAsync(original, ["-c", "core.longpaths=true", "worktree", "remove", folder], ct: ct);
    }

    private async Task AddNewBranchAsync(string repository, string folder, string name, string tracking, string start, CancellationToken ct)
    {
        var existed = await HasBranchAsync(repository, name, ct);
        try
        {
            await RunAsync(repository, ["worktree", "add", "--quiet", tracking, "-b", name, folder, start], ct: ct);
        }
        catch (GitException) when (!existed)
        {
            // Git creates the branch first and leaves it behind. If the folder was created after all, Git refuses this.
            await Runner.RunAsync(repository, ["branch", "-D", "--", name], ct: CancellationToken.None);
            throw;
        }
    }

    private static FolderCheck CheckFolder(string folder)
    {
        try
        {
            if (!Path.IsPathFullyQualified(folder) || File.Exists(folder)) return new(FolderProblem.NotValid);
            var full = new DirectoryInfo(folder);
            for (var parent = full.Parent; parent is not null; parent = parent.Parent)
            {
                if (IsRepository(parent.FullName)) return new(FolderProblem.InsideRepository, parent.FullName);
            }
            if (!full.Root.Exists) return new(FolderProblem.NotValid);
            return new(full.Exists && full.EnumerateFileSystemInfos().Any() ? FolderProblem.NotEmpty : FolderProblem.None);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return new(FolderProblem.NotValid);
        }
    }

    /// <summary>Also true for a Git folder itself, such as a bare repository.</summary>
    private static bool IsRepository(string folder) => RepositoryFinder.IsRepository(folder)
        || (File.Exists(Path.Combine(folder, "HEAD")) && Directory.Exists(Path.Combine(folder, "objects")) && Directory.Exists(Path.Combine(folder, "refs")));

    /// <summary>Windows renames a folder only if no program has it or anything inside it open. Git itself would delete what it can and then fail.</summary>
    private static async Task CheckNotInUseAsync(string folder)
    {
        var other = $"{folder}-{Guid.NewGuid():N}";
        if (!await TryMoveAsync(folder, other))
            throw new GitException(GitErrorKind.FolderInUse, $"A program is using '{folder}'. Nothing was removed.");
        if (!await TryMoveAsync(other, folder))
            throw new GitException(GitErrorKind.FolderInUse, $"A program is using '{folder}', which is now named '{other}'. Close the program and rename the folder back.");
    }

    private static async Task<bool> TryMoveAsync(string from, string to)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                Directory.Move(from, to);
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                if (attempt == Attempts) return false;
                await Task.Delay(AttemptWait);
            }
        }
    }
}
