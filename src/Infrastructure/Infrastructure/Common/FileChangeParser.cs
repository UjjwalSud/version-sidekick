namespace VersionSidekick.Infrastructure.Common;

/// <summary>Parses <c>git diff --name-status -z</c> and Git's change codes.</summary>
public static class FileChangeParser
{
    public static IReadOnlyList<FileChange> Parse(string output)
    {
        var fields = output.Split('\0', StringSplitOptions.RemoveEmptyEntries);
        var files = new List<FileChange>();
        for (var i = 0; i < fields.Length;)
        {
            var code = fields[i++][0];
            var oldPath = code is 'R' or 'C' ? fields[i++] : null;
            files.Add(Create(code, fields[i++], oldPath));
        }
        return files;
    }

    public static FileChange Create(char code, string path, string? oldPath)
    {
        var kind = code switch
        {
            'A' => ChangeKind.Added,
            'D' => ChangeKind.Deleted,
            'R' => ChangeKind.Renamed,
            'C' => ChangeKind.Copied,
            'T' => ChangeKind.TypeChanged,
            'U' => ChangeKind.Conflicted,
            _ => ChangeKind.Modified,
        };
        return new FileChange(path, kind, kind is ChangeKind.Renamed or ChangeKind.Copied ? oldPath : null);
    }
}
