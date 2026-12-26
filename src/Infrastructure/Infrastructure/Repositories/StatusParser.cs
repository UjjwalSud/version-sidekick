using System.Globalization;

namespace VersionSidekick.Infrastructure.Repositories;

/// <summary>Parses <c>git status --porcelain=v2 --branch -z</c>.</summary>
public static class StatusParser
{
    public static RepositoryStatus Parse(string output, PausedOperation operation)
    {
        string? branch = null, head = null, upstream = null;
        int ahead = 0, behind = 0;
        var hasCounts = false;
        List<FileChange> staged = [], unstaged = [], conflicted = [];

        var entries = output.Split('\0', StringSplitOptions.RemoveEmptyEntries);
        for (var i = 0; i < entries.Length; i++)
        {
            var entry = entries[i];
            switch (entry[0])
            {
                case '#':
                    var header = entry.Split(' ');
                    if (header[1] == "branch.oid" && header[2] != "(initial)") head = header[2];
                    else if (header[1] == "branch.head" && header[2] != "(detached)") branch = header[2];
                    else if (header[1] == "branch.upstream") upstream = header[2];
                    else if (header[1] == "branch.ab")
                    {
                        hasCounts = true;
                        ahead = int.Parse(header[2].AsSpan(1), CultureInfo.InvariantCulture);
                        behind = int.Parse(header[3].AsSpan(1), CultureInfo.InvariantCulture);
                    }
                    break;
                case '1':
                    AddChange(entry[2], entry[3], entry.Split(' ', 9)[8], null);
                    break;
                case '2': // Renamed or copied: the old path is the next entry.
                    AddChange(entry[2], entry[3], entry.Split(' ', 10)[9], entries[++i]);
                    break;
                case 'u':
                    conflicted.Add(new FileChange(entry.Split(' ', 11)[10], ChangeKind.Conflicted));
                    break;
                case '?':
                    unstaged.Add(new FileChange(entry[2..], ChangeKind.Untracked));
                    break;
            }
        }

        // Git leaves out the counts when the upstream branch no longer exists or there are no local commits yet.
        if (!hasCounts) upstream = null;

        return new RepositoryStatus(branch, head, upstream, ahead, behind, operation, staged, unstaged, conflicted);

        void AddChange(char index, char workTree, string path, string? oldPath)
        {
            if (index != '.') staged.Add(FileChangeParser.Create(index, path, oldPath));
            if (workTree != '.') unstaged.Add(FileChangeParser.Create(workTree, path, oldPath));
        }
    }
}
