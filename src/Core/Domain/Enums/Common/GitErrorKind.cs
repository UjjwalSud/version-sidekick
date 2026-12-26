namespace MyGit.Domain.Enums.Common;

public enum GitErrorKind
{
    Other,
    GitNotFound,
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
}
