namespace VersionSidekick.Presentation.Diffs;

/// <summary>One line of a diff. A class, not a record, because a list needs to tell equal lines apart to select them.</summary>
/// <param name="number">Line number, or null for headings and blanks.</param>
/// <param name="source">The line as it is in the file.</param>
public class DiffLineViewModel(int? number, string source, DiffLineKind kind, IReadOnlyList<CodeToken> tokens)
{
    public int? Number { get; } = number;

    public string Source { get; } = source;

    /// <summary>The line as it is shown, with tabs as spaces.</summary>
    public string Text { get; } = Expand(source);

    public DiffLineKind Kind { get; } = kind;

    public IReadOnlyList<CodeToken> Tokens { get; } = tokens;

    public bool IsCode => Kind is not (DiffLineKind.Blank or DiffLineKind.Heading);

    public string Marker => Kind switch
    {
        DiffLineKind.Added => "+",
        DiffLineKind.Removed => "−",
        _ => "",
    };

    /// <summary>Depth of the indent guides, in columns. Empty lines continue the guides around them.</summary>
    public int Indent { get; set; }

    public static DiffLineViewModel CreateBlank() => new(null, "", DiffLineKind.Blank, []);

    public static string Expand(string source) => source.Replace("\t", "    ");
}
