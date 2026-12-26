using System.Globalization;

namespace VersionSidekick.Infrastructure.Common;

/// <summary>Builds <c>git log</c> commands and parses their output.</summary>
public static class CommitParser
{
    private const string Format = "--format=%H%x00%h%x00%P%x00%an%x00%ae%x00%aI%x00%s%x00%b";
    private const int FieldCount = 8;

    public static string[] LogCommand(params string[] range) =>
        ["log", "-z", "--no-show-signature", "--no-color", "--encoding=UTF-8", Format, .. range];

    public static IReadOnlyList<Commit> Parse(string output)
    {
        var fields = output.Split('\0');
        var commits = new List<Commit>();
        for (var i = 0; i + FieldCount <= fields.Length; i += FieldCount)
        {
            commits.Add(new Commit(
                fields[i],
                fields[i + 1],
                fields[i + 2].Split(' ', StringSplitOptions.RemoveEmptyEntries),
                fields[i + 3],
                fields[i + 4],
                DateTimeOffset.Parse(fields[i + 5], CultureInfo.InvariantCulture),
                fields[i + 6],
                fields[i + 7].Trim()));
        }
        return commits;
    }
}
