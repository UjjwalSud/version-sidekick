using System.Globalization;

namespace VersionSidekick.Presentation.Diffs;

/// <summary>Selected code, from any character to any other. Headings and padding are never part of it.</summary>
/// <param name="lines">All lines of the comparison.</param>
/// <param name="anchor">Where the selection started.</param>
/// <param name="caret">Where it ends now. Can be before the anchor.</param>
public class CodeSelection(IReadOnlyList<DiffLineViewModel> lines, CodePosition anchor, CodePosition caret)
{
    public CodePosition Anchor { get; } = anchor;

    public CodePosition Caret { get; } = caret;

    public bool IsEmpty => Anchor == Caret;

    private CodePosition Start => Anchor.CompareTo(Caret) <= 0 ? Anchor : Caret;

    private CodePosition End => Anchor.CompareTo(Caret) <= 0 ? Caret : Anchor;

    public static CodeSelection All(IReadOnlyList<DiffLineViewModel> lines) => Lines(lines, 0, lines.Count - 1);

    /// <summary>Selects whole lines. The second line can be before the first.</summary>
    public static CodeSelection Lines(IReadOnlyList<DiffLineViewModel> lines, int from, int to)
    {
        CodePosition start = new(Math.Min(from, to), 0), end = new(Math.Max(from, to), lines[Math.Max(from, to)].Text.Length);
        return from <= to ? new(lines, start, end) : new(lines, end, start);
    }

    /// <summary>Selects the word at a position, or the spaces or the symbol there.</summary>
    public static CodeSelection Word(IReadOnlyList<DiffLineViewModel> lines, CodePosition position)
    {
        var line = lines[position.Line];
        var text = line.Text;
        if (text.Length == 0) return new(lines, position, position);
        var at = Math.Min(position.Column, text.Length - 1);
        // Just after a word still counts as on it.
        if (at > 0 && at == position.Column && KindOf(text[at]) != 'w' && KindOf(text[at - 1]) == 'w') at--;
        var kind = KindOf(text[at]);
        int start = at, end = at + 1;
        if (kind == 's')
        {
            start = line.Columns.Previous(at + 1);
            end = line.Columns.Next(start);
        }
        else
        {
            while (start > 0 && KindOf(text[start - 1]) == kind) start--;
            while (end < text.Length && KindOf(text[end]) == kind) end++;
        }
        return new(lines, new(position.Line, start), new(position.Line, end));
    }

    public CodeSelection ExtendTo(CodePosition position) => new(lines, Anchor, position);

    /// <summary>The selected part of a line, or null if there is none.</summary>
    public CodeRange? GetRange(int line)
    {
        if (IsEmpty || line < Start.Line || line > End.Line || !lines[line].IsCode) return null;
        var range = new CodeRange(line == Start.Line ? Start.Column : 0, line == End.Line ? End.Column : lines[line].Text.Length, line < End.Line);
        return range.Start == range.End && !range.Continues ? null : range;
    }

    /// <summary>The selected code as it is in the file, or null if there is none.</summary>
    public string? GetText()
    {
        if (IsEmpty) return null;
        var parts = new List<string>();
        for (var i = Start.Line; i <= End.Line; i++)
        {
            var line = lines[i];
            if (!line.IsCode) continue;
            var start = i == Start.Line ? line.Columns.ToSource(Start.Column) : 0;
            var end = i == End.Line ? line.Columns.ToSource(End.Column) : line.Source.Length;
            parts.Add(line.Source[start..end]);
        }
        return parts.Count == 0 || parts is [""] ? null : string.Join(Environment.NewLine, parts);
    }

    /// <summary>w: word, b: blank, s: symbol.</summary>
    private static char KindOf(char c) => char.IsLetterOrDigit(c) || c == '_' || char.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark ? 'w'
        : char.IsWhiteSpace(c) ? 'b' : 's';
}
