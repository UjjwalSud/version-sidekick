namespace VersionSidekick.Domain.Enums.Common;

public enum GitErrorKind
{
    Other,
    GitNotFound,
    UnsupportedGit,
    FolderNotFound,
    NotARepository,
    UnsafeRepository,
    RepositoryLocked,
    MissingIdentity,
    NothingToCommit,
    NoUpstream,
    WouldOverwriteChanges,
    Conflict,
    BranchNotMerged,
    Authentication,
    Network,
    RemoteNotFound,
    PushRejected,
    PushDeclined,
    Diverged,
    UncommittedChanges,
    NoBranch,
    FolderInUse,
    BranchInUse,
}
