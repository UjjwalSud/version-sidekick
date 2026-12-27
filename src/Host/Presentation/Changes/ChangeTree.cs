namespace VersionSidekick.Presentation.Changes;

/// <summary>Puts files in their folders: folders first, then files, by name.</summary>
public static class ChangeTree
{
    /// <summary>Walks through the tree from top to bottom.</summary>
    /// <param name="addFolder">Receives a folder, all files in it and its depth. Returns false to skip what is inside.</param>
    /// <param name="addFile">Receives a file and its depth.</param>
    public static void Walk(IReadOnlyList<WorkingFileViewModel> files, Func<ChangeFolder, IReadOnlyList<WorkingFileViewModel>, int, bool> addFolder,
        Action<WorkingFileViewModel, int> addFile) => Walk(files, "", 0, addFolder, addFile);

    private static void Walk(IReadOnlyList<WorkingFileViewModel> files, string parent, int depth,
        Func<ChangeFolder, IReadOnlyList<WorkingFileViewModel>, int, bool> addFolder, Action<WorkingFileViewModel, int> addFile)
    {
        var groups = files.ToLookup(f => FindFolder(f.Path, parent));
        foreach (var group in groups.Where(g => g.Key is not null).OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase))
        {
            List<WorkingFileViewModel> inside = [.. group];
            var path = group.Key!;
            // Join folders that contain only one folder.
            while (FindFolder(inside[0].Path, path) is { } next && inside.TrueForAll(f => f.Path.StartsWith(next, StringComparison.Ordinal))) path = next;
            if (addFolder(new ChangeFolder(path.TrimEnd('/'), path[parent.Length..^1]), inside, depth)) Walk(inside, path, depth + 1, addFolder, addFile);
        }
        foreach (var file in groups[null].OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase)) addFile(file, depth);
    }

    /// <summary>The folder directly below the parent that holds the file, or null if the file is in the parent. Both end with "/".</summary>
    private static string? FindFolder(string path, string parent)
    {
        // A separate repository is listed as a folder. Here it counts as a file.
        var end = path.IndexOf('/', parent.Length);
        return end < 0 || end == path.Length - 1 ? null : path[..(end + 1)];
    }
}
