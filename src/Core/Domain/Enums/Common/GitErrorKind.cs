namespace VersionSidekick.Domain.Enums.Common;

public enum GitErrorKind
{
    Other,
    GitNotFound,
    UnsupportedGit,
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
}
