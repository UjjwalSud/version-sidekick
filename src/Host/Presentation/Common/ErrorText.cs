namespace VersionSidekick.Presentation.Common;

/// <summary>Explains failures in plain words. Git's own message goes to the output panel.</summary>
public static class ErrorText
{
    /// <summary>Failures that only need the user to do something first are warnings.</summary>
    public static OutputKind KindOf(GitException error) => error.Kind is GitErrorKind.MissingIdentity or GitErrorKind.NothingToCommit
        or GitErrorKind.NoUpstream or GitErrorKind.WouldOverwriteChanges or GitErrorKind.Conflict or GitErrorKind.BranchNotMerged
        or GitErrorKind.PushRejected or GitErrorKind.Diverged
        or GitErrorKind.UncommittedChanges or GitErrorKind.NoBranch or GitErrorKind.FolderInUse ? OutputKind.Warning : OutputKind.Error;

    /// <summary>How serious a failure is for the application log.</summary>
    public static LogLevel LevelOf(Exception error) => error is GitException git && KindOf(git) == OutputKind.Warning ? LogLevel.Warning : LogLevel.Error;

    /// <summary>The technical details of an error that the app did not expect go to the application log.</summary>
    public static string For(Exception error) => error is GitException git ? For(git) : "Something went wrong. The details are in the application log.";

    public static string For(GitException error) => error.Kind switch
    {
        GitErrorKind.GitNotFound => "Git was not found. Install Git for Windows and try again.",
        GitErrorKind.UnsupportedGit => "VersionSidekick needs Git 2.32 or newer. Update Git for Windows and try again.",
        GitErrorKind.FolderNotFound => "The folder was not found. It may have been moved, or its drive is not connected.",
        GitErrorKind.NotARepository => "This folder is not a Git repository.",
        GitErrorKind.UnsafeRepository => "Git blocked this repository because another user owns the folder.",
        GitErrorKind.RepositoryLocked => "Another Git process is using this repository. Try again shortly.",
        GitErrorKind.MissingIdentity => "Set your Git name and email before committing.",
        GitErrorKind.NothingToCommit => "There is nothing to commit.",
        GitErrorKind.NoUpstream => "This branch is not published yet.",
        GitErrorKind.WouldOverwriteChanges => "This would overwrite your uncommitted changes. Commit or stash them first.",
        GitErrorKind.Conflict => "There are conflicts to resolve.",
        GitErrorKind.BranchNotMerged => "This branch has commits that are not merged.",
        GitErrorKind.Authentication => "Sign-in to the remote failed. Check your Git credentials.",
        GitErrorKind.Network => "The remote could not be reached. Check your connection.",
        GitErrorKind.RemoteNotFound => "The remote repository was not found.",
        GitErrorKind.PushRejected => "The remote has newer commits. Pull first, then push again.",
        GitErrorKind.PushDeclined => "The remote refused the push. Git Output shows the reason.",
        GitErrorKind.Diverged => "Both sides have new commits, and your Git settings only allow a fast-forward.",
        GitErrorKind.UncommittedChanges => "This folder has uncommitted changes or new files. Commit or discard them first.",
        GitErrorKind.NoBranch => "No branch is checked out here, so commits could be lost. Create or switch to a branch first.",
        GitErrorKind.FolderInUse => "Another program is using this folder. Close it, then try again.",
        GitErrorKind.BranchInUse => "This branch is open in another folder, so it cannot be opened here or deleted.",
        _ => error.Message.Split('\n')[0],
    };
}
