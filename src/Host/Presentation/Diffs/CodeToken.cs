namespace VersionSidekick.Presentation.Diffs;

/// <summary>A piece of a line that has one colour.</summary>
public readonly record struct CodeToken(int Start, int Length, TokenKind Kind);
