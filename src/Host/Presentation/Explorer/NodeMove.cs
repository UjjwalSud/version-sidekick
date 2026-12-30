namespace VersionSidekick.Presentation.Explorer;

/// <summary>A row that was dragged to another place.</summary>
/// <param name="Before">The row that now follows it, or null if it is the last one.</param>
public record NodeMove(TreeNodeViewModel Node, TreeNodeViewModel? Before);
