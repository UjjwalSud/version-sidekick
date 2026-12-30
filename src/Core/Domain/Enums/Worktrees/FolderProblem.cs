namespace VersionSidekick.Domain.Enums.Worktrees;

/// <summary>Why a folder cannot hold a new worktree.</summary>
public enum FolderProblem
{
    None,
    NotValid,
    NotEmpty,
    InsideRepository,
}
