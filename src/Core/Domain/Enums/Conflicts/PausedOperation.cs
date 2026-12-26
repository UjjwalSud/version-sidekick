namespace VersionSidekick.Domain.Enums.Conflicts;

/// <summary>A Git operation that stopped halfway, usually because of conflicts.</summary>
public enum PausedOperation { None, Merge, Rebase, CherryPick, Revert }
