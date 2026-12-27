namespace VersionSidekick.Presentation.Diffs;

/// <summary>A place between two characters of the code as shown, with tabs as spaces.</summary>
/// <param name="Line">Index of the line in the comparison.</param>
/// <param name="Column">Number of characters before the place.</param>
public readonly record struct CodePosition(int Line, int Column) : IComparable<CodePosition>
{
    public int CompareTo(CodePosition other) => (Line, Column).CompareTo((other.Line, other.Column));
}
