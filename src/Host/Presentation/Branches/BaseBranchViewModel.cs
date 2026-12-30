namespace VersionSidekick.Presentation.Branches;

/// <summary>Where a new branch can start.</summary>
/// <param name="Branch">Null for the current commit.</param>
public record BaseBranchViewModel(string Name, Branch? Branch);
