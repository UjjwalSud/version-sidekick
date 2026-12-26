namespace VersionSidekick.Presentation.Diffs;

/// <summary>One line of a diff.</summary>
public record DiffLineViewModel(int? Number, string Text, DiffLineKind Kind, IReadOnlyList<CodeToken> Tokens)
{
    public static DiffLineViewModel Blank { get; } = new(null, "", DiffLineKind.Blank, []);

    public string Marker => Kind switch
    {
        DiffLineKind.Added => "+",
        DiffLineKind.Removed => "−",
        _ => "",
    };

    /// <summary>Depth of the indent guides, in columns. Empty lines continue the guides around them.</summary>
    public int Indent { get; set; }
}
