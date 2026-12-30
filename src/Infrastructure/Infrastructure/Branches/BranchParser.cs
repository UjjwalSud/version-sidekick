using System.Globalization;

namespace VersionSidekick.Infrastructure.Branches;

/// <summary>Parses <c>git for-each-ref</c> with <see cref="Format"/>.</summary>
public static class BranchParser
{
    public const string Format =
        "--format=%(refname)%00%(HEAD)%00%(upstream:short)%00%(upstream:track,nobracket)%00%(objectname)%00%(symref)%00%(worktreepath)";

    public static IReadOnlyList<Branch> Parse(string output)
    {
        const string local = "refs/heads/", remote = "refs/remotes/";
        var branches = new List<Branch>();
        foreach (var line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var fields = line.Split('\0');
            if (fields[5].Length > 0) continue; // An alias such as origin/HEAD.

            var isRemote = fields[0].StartsWith(remote, StringComparison.Ordinal);
            branches.Add(new Branch(
                fields[0][(isRemote ? remote : local).Length..],
                isRemote,
                fields[1] == "*",
                fields[2].Length > 0 ? fields[2] : null,
                Count(fields[3], "ahead "),
                Count(fields[3], "behind "),
                fields[4],
                fields[6].Length > 0 ? Path.GetFullPath(fields[6]) : null));
        }
        return branches;

        static int Count(string track, string label)
        {
            var part = track.Split(", ").FirstOrDefault(p => p.StartsWith(label, StringComparison.Ordinal));
            return part is null ? 0 : int.Parse(part.AsSpan(label.Length), CultureInfo.InvariantCulture);
        }
    }
}
