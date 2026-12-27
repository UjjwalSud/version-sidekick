namespace VersionSidekick.Presentation.Diffs;

/// <summary>The selected part of one line.</summary>
/// <param name="Continues">Whether the selection goes on in the next line.</param>
public readonly record struct CodeRange(int Start, int End, bool Continues);
