namespace VersionSidekick.Domain.Changes;

/// <summary>A changed file. Paths are relative to the repository root and use forward slashes.</summary>
public record FileChange(string Path, ChangeKind Kind, string? OldPath = null);
