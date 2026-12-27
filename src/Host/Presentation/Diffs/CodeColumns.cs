using System.Globalization;

namespace VersionSidekick.Presentation.Diffs;

/// <summary>
/// The columns of a line where a selection can start or end. A tab is shown as several spaces, and some characters,
/// such as emoji, are stored as several; a selection takes all of them or none.
/// </summary>
public class CodeColumns
{
    private readonly int _length;

    /// <summary>Each allowed column, and the index in the file's line. Null when every column is allowed and they are the same.</summary>
    private readonly List<(int Column, int Source)>? _stops;

    public CodeColumns(string source)
    {
        _length = source.Length;
        if (!source.AsSpan().ContainsAnyExceptInRange(' ', '~')) return;
        _stops = [];
        var column = 0;
        for (var i = 0; i < source.Length;)
        {
            _stops.Add((column, i));
            var length = StringInfo.GetNextTextElementLength(source.AsSpan(i));
            column += source[i] == '\t' ? DiffLineViewModel.TabSize : length;
            i += length;
        }
        _stops.Add((column, source.Length));
        _length = column;
    }

    /// <summary>The closest allowed column.</summary>
    public int Snap(int column)
    {
        column = Math.Clamp(column, 0, _length);
        if (_stops is null) return column;
        var i = Find(column);
        if (i == _stops.Count - 1) return _length;
        int before = _stops[i].Column, after = _stops[i + 1].Column;
        return column - before < after - column ? before : after;
    }

    public int Next(int column) => _stops is null ? Math.Min(column + 1, _length) : _stops[Math.Min(Find(column) + 1, _stops.Count - 1)].Column;

    public int Previous(int column) => column <= 0 ? 0 : _stops is null ? column - 1 : _stops[Find(column - 1)].Column;

    public int ToSource(int column) => _stops is null ? Math.Clamp(column, 0, _length) : _stops[Find(column)].Source;

    /// <summary>The last stop at or before a column.</summary>
    private int Find(int column)
    {
        int low = 0, high = _stops!.Count - 1;
        while (low < high)
        {
            var middle = (low + high + 1) / 2;
            if (_stops[middle].Column <= column) low = middle;
            else high = middle - 1;
        }
        return low;
    }
}
