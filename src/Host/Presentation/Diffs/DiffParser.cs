using System.Globalization;
using System.Text.RegularExpressions;

namespace VersionSidekick.Presentation.Diffs;

/// <summary>Turns Git's unified diff text into lines for the side-by-side and unified views.</summary>
public static partial class DiffParser
{
    /// <summary>Shown in place of a diff that would slow the app down.</summary>
    public const string TooLarge = "This comparison is too large to show.";

    public static DiffContent Parse(string diff, string path, bool showFileNames = false)
    {
        List<DiffLineViewModel> left = [], right = [], unified = [], removed = [], added = [];
        int oldLine = 0, newLine = 0, oldLeft = 0, newLeft = 0, addedCount = 0, removedCount = 0;
        SyntaxHighlighter oldCode = new(path), newCode = new(path);
        var oldName = "";
        var combined = false; // Conflicts compare two parents, with two marker columns and no reliable counts.

        foreach (var raw in diff.Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            var hunk = HunkHeader().Match(line);
            if (hunk.Success && (combined || (oldLeft <= 0 && newLeft <= 0)))
            {
                Flush();
                combined = line.StartsWith("@@@", StringComparison.Ordinal);
                oldLine = Number(hunk.Groups[1], 0);
                oldLeft = Number(hunk.Groups[2], 1);
                newLine = Number(hunk.Groups[3], 0);
                newLeft = Number(hunk.Groups[4], 1);
                oldCode.Reset();
                newCode.Reset();
                AddHeading(line);
            }
            else if (combined && line.Length >= 2) Add(line[..2].Contains('+') ? '+' : line[..2].Contains('-') ? '-' : ' ', line[2..]);
            else if (!combined && (oldLeft > 0 || newLeft > 0) && line.Length > 0 && line[0] is ' ' or '+' or '-') Add(line[0], line[1..]);
            else if (line.StartsWith("--- ", StringComparison.Ordinal)) oldName = FileName(line);
            else if (showFileNames && line.StartsWith("+++ ", StringComparison.Ordinal))
            {
                Flush();
                var name = line.EndsWith("/dev/null", StringComparison.Ordinal) ? oldName : FileName(line);
                (oldCode, newCode) = (new SyntaxHighlighter(name), new SyntaxHighlighter(name));
                AddHeading(name);
            }
            else if (line.StartsWith("Binary files", StringComparison.Ordinal)) AddHeading(showFileNames ? line : "Binary file. Its contents cannot be compared.");
            else if (line == TooLarge) AddHeading(line);
        }
        Flush();
        SetIndents(left);
        SetIndents(right);
        SetIndents(unified);
        return new DiffContent(left, right, unified, addedCount, removedCount);

        void Add(char marker, string text)
        {
            text = text.Replace("\t", "    ");
            switch (marker)
            {
                case '-':
                    removed.Add(new DiffLineViewModel(oldLine++, text, DiffLineKind.Removed, oldCode.Highlight(text)));
                    oldLeft--;
                    removedCount++;
                    break;
                case '+':
                    added.Add(new DiffLineViewModel(newLine++, text, DiffLineKind.Added, newCode.Highlight(text)));
                    newLeft--;
                    addedCount++;
                    break;
                default:
                    Flush();
                    left.Add(new DiffLineViewModel(oldLine++, text, DiffLineKind.Context, oldCode.Highlight(text)));
                    var context = new DiffLineViewModel(newLine++, text, DiffLineKind.Context, newCode.Highlight(text));
                    right.Add(context);
                    unified.Add(context);
                    oldLeft--;
                    newLeft--;
                    break;
            }
        }

        // Puts removed and added lines next to each other, padding the shorter side.
        void Flush()
        {
            unified.AddRange(removed);
            unified.AddRange(added);
            for (var i = 0; i < Math.Max(removed.Count, added.Count); i++)
            {
                left.Add(i < removed.Count ? removed[i] : DiffLineViewModel.Blank);
                right.Add(i < added.Count ? added[i] : DiffLineViewModel.Blank);
            }
            removed.Clear();
            added.Clear();
        }

        void AddHeading(string text)
        {
            var heading = new DiffLineViewModel(null, text, DiffLineKind.Heading, []);
            left.Add(heading);
            right.Add(heading);
            unified.Add(heading);
        }
    }

    /// <summary>An empty line takes the smaller indent of the lines around it, so that the guides are unbroken.</summary>
    private static void SetIndents(List<DiffLineViewModel> lines)
    {
        var previous = 0;
        for (var i = 0; i < lines.Count; i++)
        {
            if (lines[i].Kind is DiffLineKind.Blank or DiffLineKind.Heading) continue;
            if (!string.IsNullOrWhiteSpace(lines[i].Text))
            {
                lines[i].Indent = previous = Indent(lines[i]);
                continue;
            }
            var next = i + 1;
            while (next < lines.Count && lines[next].Kind != DiffLineKind.Heading && string.IsNullOrWhiteSpace(lines[next].Text)) next++;
            var indent = next < lines.Count ? Math.Min(previous, Indent(lines[next])) : 0;
            for (; i < next; i++) if (lines[i].Kind != DiffLineKind.Blank) lines[i].Indent = indent;
            i--;
        }

        static int Indent(DiffLineViewModel line) => line.Text.Length - line.Text.TrimStart().Length;
    }

    /// <summary>Reads "+++ b/name". Git adds a tab after names with spaces.</summary>
    private static string FileName(string line) => line[4..].TrimEnd('\t') is var name && name.Length > 2 && name[1] == '/' ? name[2..] : name;

    private static int Number(Group group, int fallback) =>
        group.Success ? int.Parse(group.ValueSpan, CultureInfo.InvariantCulture) : fallback;

    [GeneratedRegex(@"^@@+ -(\d+)(?:,(\d+))? (?:-\d+(?:,\d+)? )*\+(\d+)(?:,(\d+))? @@")]
    private static partial Regex HunkHeader();
}
