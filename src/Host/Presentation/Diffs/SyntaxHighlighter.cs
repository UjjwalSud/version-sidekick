namespace VersionSidekick.Presentation.Diffs;

/// <summary>
/// Splits code into coloured pieces, one line at a time. It is deliberately simple: a diff rarely
/// holds a whole file, so a full parser would not have enough to work with.
/// </summary>
public class SyntaxHighlighter(string path)
{
    /// <summary>Longer lines, such as minified code, are shown without colours.</summary>
    private const int MaxLineLength = 2000;

    private readonly SyntaxLanguage _language = SyntaxLanguage.For(path);

    /// <summary>Open tags, each with the number of open braces inside it, as in JSX attributes.</summary>
    private readonly Stack<int> _tags = new();
    private string? _commentEnd;

    /// <summary>Forgets the previous line, because the next one is from another part of the file.</summary>
    public void Reset()
    {
        _tags.Clear();
        _commentEnd = null;
    }

    public IReadOnlyList<CodeToken> Highlight(string line)
    {
        if (line.Length > MaxLineLength || (!_language.HasCode && !_language.HasTags)) return [new CodeToken(0, line.Length, TokenKind.Plain)];

        List<CodeToken> tokens = [];
        var i = 0;
        while (i < line.Length)
        {
            var (length, kind) = Next(line, i);
            if (tokens is [.., var last] && last.Kind == kind) tokens[^1] = last with { Length = last.Length + length };
            else tokens.Add(new CodeToken(i, length, kind));
            i += length;
        }
        return tokens;
    }

    private bool IsInTag => _tags.TryPeek(out var braces) && braces == 0;

    private (int Length, TokenKind Kind) Next(string line, int i)
    {
        if (_commentEnd is not null) return Comment(line, i, i);
        if (_language.HasBlockComments && !IsInTag && StartsWith(line, i, "/*")) return Comment(line, i, i + 2, "*/");
        if (_language.HasTags && StartsWith(line, i, "<!--")) return Comment(line, i, i + 4, "-->");
        if (_language.LineComment is { } marker && !IsInTag && StartsWith(line, i, marker) && (i == 0 || line[i - 1] != ':'))
            return (line.Length - i, TokenKind.Comment);

        var c = line[i];
        if (_language.HasTags && Tag(line, i) is { } tag) return tag;
        if (!_language.HasCode && !IsInTag) return (1, TokenKind.Plain);
        if (c is '"' or '\'' or '`') return Quoted(line, i);
        if (char.IsAsciiDigit(c)) return (Count(line, i, x => char.IsAsciiLetterOrDigit(x) || x is '.' or '_'), TokenKind.Number);
        if (char.IsLetter(c) || c is '_' or '$' or '@') return Word(line, i);
        return (1, TokenKind.Plain);
    }

    private (int, TokenKind) Comment(string line, int start, int searchFrom, string? end = null)
    {
        _commentEnd = end ?? _commentEnd!;
        var close = line.IndexOf(_commentEnd, searchFrom, StringComparison.Ordinal);
        if (close < 0) return (line.Length - start, TokenKind.Comment);
        var length = close + _commentEnd.Length - start;
        _commentEnd = null;
        return (length, TokenKind.Comment);
    }

    /// <summary>Handles tag brackets, tag names, and the braces that hold code inside a tag.</summary>
    private (int, TokenKind)? Tag(string line, int i)
    {
        var c = line[i];
        if (i > 0 && _tags.Count > 0 && (line[i - 1] == '<' || (line[i - 1] == '/' && i > 1 && line[i - 2] == '<')) && char.IsLetter(c))
            return (Count(line, i, x => char.IsLetterOrDigit(x) || x is '.' or ':' or '-' or '_'), char.IsUpper(c) ? TokenKind.Type : TokenKind.Tag);

        // "List<string>" and "a < b" are not tags.
        if (c == '<' && !IsInTag && i + 1 < line.Length && (i == 0 || !(char.IsLetterOrDigit(line[i - 1]) || line[i - 1] is '_' or ')')))
        {
            var length = line[i + 1] == '/' ? 2 : 1;
            if (i + length < line.Length && (char.IsLetter(line[i + length]) || (length == 2 && line[i + length] == '>')))
            {
                _tags.Push(0);
                return (length, TokenKind.Bracket);
            }
            if (line[i + 1] == '>') return (2, TokenKind.Bracket);
        }

        if (_tags.Count == 0) return null;
        if (IsInTag && (c == '>' || StartsWith(line, i, "/>") || StartsWith(line, i, "?>")))
        {
            _tags.Pop();
            return (c == '>' ? 1 : 2, TokenKind.Bracket);
        }
        if (_language.HasCode && c == '{') _tags.Push(_tags.Pop() + 1);
        else if (_language.HasCode && c == '}' && !IsInTag) _tags.Push(_tags.Pop() - 1);
        else return null;
        return (1, TokenKind.Plain);
    }

    private (int, TokenKind) Quoted(string line, int i)
    {
        var end = i + 1;
        while (end < line.Length && line[end] != line[i]) end += line[end] == '\\' && !IsInTag ? 2 : 1;
        // An apostrophe in ordinary text has no partner.
        if (end >= line.Length && line[i] == '\'') return (1, TokenKind.Plain);
        end = Math.Min(end + 1, line.Length);
        var isKey = path.EndsWith(".json", StringComparison.OrdinalIgnoreCase) && line.AsSpan(end).TrimStart().StartsWith(":");
        return (end - i, isKey ? TokenKind.Attribute : TokenKind.Text);
    }

    private (int, TokenKind) Word(string line, int i)
    {
        var inTag = IsInTag;
        var length = 1 + Count(line, i + 1, x => char.IsLetterOrDigit(x) || x is '_' or '$' || (inTag && (x is '-' or ':' or '.')));
        if (inTag) return (length, TokenKind.Attribute);
        var word = line.Substring(i, length);
        var isMember = i > 0 && line[i - 1] == '.';
        if (!isMember && _language.KeywordSet.Contains(word)) return (length, TokenKind.Keyword);
        if (i + length < line.Length && line[i + length] == '(') return (length, TokenKind.Method);
        return (length, char.IsUpper(word[0]) && !isMember ? TokenKind.Type : TokenKind.Name);
    }

    private static int Count(string line, int start, Func<char, bool> match)
    {
        var end = start;
        while (end < line.Length && match(line[end])) end++;
        return end - start;
    }

    private static bool StartsWith(string line, int i, string text) => string.CompareOrdinal(line, i, text, 0, text.Length) == 0;
}
