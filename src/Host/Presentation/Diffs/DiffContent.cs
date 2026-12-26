namespace VersionSidekick.Presentation.Diffs;

/// <summary>A parsed diff. Left and Right always have the same number of lines, so they scroll together.</summary>
public record DiffContent(
    IReadOnlyList<DiffLineViewModel> Left,
    IReadOnlyList<DiffLineViewModel> Right,
    IReadOnlyList<DiffLineViewModel> Unified,
    int Added,
    int Removed)
{
    public static DiffContent Empty { get; } = new([], [], [], 0, 0);
}
