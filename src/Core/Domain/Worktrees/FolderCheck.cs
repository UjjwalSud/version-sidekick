namespace VersionSidekick.Domain.Worktrees;

/// <summary>Whether a folder can hold a new worktree.</summary>
/// <param name="Repository">The repository that the folder is inside, or null.</param>
public record FolderCheck(FolderProblem Problem, string? Repository = null);
