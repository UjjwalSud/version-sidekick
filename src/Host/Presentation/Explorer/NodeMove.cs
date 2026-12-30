namespace VersionSidekick.Presentation.Explorer;

/// <summary>A repository or folder that was dragged to another place.</summary>
/// <param name="Folder">The folder that a repository was dropped in, or null for none.</param>
/// <param name="Before">The row that now follows it, or null if it is the last one.</param>
public record NodeMove(TreeNodeViewModel Node, TreeNodeViewModel? Folder, TreeNodeViewModel? Before);
