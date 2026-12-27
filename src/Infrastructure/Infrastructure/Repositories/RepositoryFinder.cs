namespace VersionSidekick.Infrastructure.Repositories;

/// <summary>Finds repositories by their <c>.git</c> entry. Only reads folders, and runs no Git command.</summary>
public static class RepositoryFinder
{
    private const int MaxDepth = 6;
    private const int ReportEvery = 100;

    /// <summary>Skips hidden and system folders, and those that may not be read.</summary>
    private static readonly EnumerationOptions Visible = new() { IgnoreInaccessible = true, AttributesToSkip = FileAttributes.Hidden | FileAttributes.System };

    public static IReadOnlyList<string> Find(string folder, IProgress<string>? progress, CancellationToken ct)
    {
        var root = new DirectoryInfo(Path.GetFullPath(folder));
        if (!root.Exists) throw new GitException(GitErrorKind.FolderNotFound, $"The folder '{folder}' does not exist.");
        List<string> found = [];
        var nextReport = 0L;
        Search(root, 0);
        return found;

        void Search(DirectoryInfo current, int depth)
        {
            ct.ThrowIfCancellationRequested();
            if (Environment.TickCount64 >= nextReport)
            {
                progress?.Report($"Searching {current.FullName}");
                nextReport = Environment.TickCount64 + ReportEvery;
            }
            if (IsRepository(current.FullName))
            {
                found.Add(current.FullName);
                return;
            }
            if (depth == MaxDepth) return;
            foreach (var child in GetFolders(current)) Search(child, depth + 1);
        }
    }

    /// <summary>Whether this is the top folder of a repository. In a linked worktree, <c>.git</c> is a file.</summary>
    public static bool IsRepository(string folder)
    {
        var git = Path.Combine(folder, ".git");
        return File.Exists(git) || File.Exists(Path.Combine(git, "HEAD"));
    }

    private static List<DirectoryInfo> GetFolders(DirectoryInfo folder)
    {
        try
        {
            // Cloud folders are reparse points too, but only links have a target.
            return [.. folder.EnumerateDirectories("*", Visible).Where(f => !f.Attributes.HasFlag(FileAttributes.ReparsePoint) || f.LinkTarget is null)];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return []; // Removed, disconnected or protected meanwhile.
        }
    }
}
