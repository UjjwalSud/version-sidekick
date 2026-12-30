namespace VersionSidekick.Domain.Enums.Sync;

/// <summary>What happened when a branch was moved forward to the remote's newest commit.</summary>
public enum PullOutcome
{
    Updated,
    UpToDate,

    /// <summary>Both sides have new commits. Nothing was changed.</summary>
    Diverged,

    /// <summary>The branch is not published, there is no branch, or there is no remote.</summary>
    NothingToPullFrom,
}
