using System.Text.RegularExpressions;

namespace VersionSidekick.Infrastructure.Common;

/// <summary>Turns Git's error text into a category. The first match wins, so order matters.</summary>
public static partial class GitErrors
{
    private static readonly (string Text, GitErrorKind Kind)[] Rules =
    [
        ("dubious ownership", GitErrorKind.UnsafeRepository),
        ("not a git repository", GitErrorKind.NotARepository),
        ("must be run in a work tree", GitErrorKind.NotARepository),
        (".lock': File exists", GitErrorKind.RepositoryLocked),
        ("Please tell me who you are", GitErrorKind.MissingIdentity),
        ("unable to auto-detect email address", GitErrorKind.MissingIdentity),
        // Before "no changes added to commit", which Git also prints when a stash conflicts.
        ("CONFLICT (", GitErrorKind.Conflict),
        ("edit all merge conflicts", GitErrorKind.Conflict),
        ("nothing to commit", GitErrorKind.NothingToCommit),
        ("no changes added to commit", GitErrorKind.NothingToCommit),
        ("nothing added to commit", GitErrorKind.NothingToCommit),
        ("no upstream", GitErrorKind.NoUpstream),
        ("There is no tracking information", GitErrorKind.NoUpstream),
        ("HEAD does not point to a branch", GitErrorKind.NoUpstream),
        ("You are not currently on a branch", GitErrorKind.NoUpstream),
        ("would be overwritten", GitErrorKind.WouldOverwriteChanges),
        ("cannot pull with rebase", GitErrorKind.WouldOverwriteChanges),
        ("cannot rebase: You have", GitErrorKind.WouldOverwriteChanges),
        ("Not possible to fast-forward", GitErrorKind.Diverged),
        ("unmerged files", GitErrorKind.Conflict),
        ("contains modified or untracked files", GitErrorKind.UncommittedChanges),
        ("not fully merged", GitErrorKind.BranchNotMerged),
        ("used by worktree at", GitErrorKind.BranchInUse),
        // The same, in older versions of Git.
        ("checked out at '", GitErrorKind.BranchInUse),
        ("Authentication failed", GitErrorKind.Authentication),
        ("could not read Username", GitErrorKind.Authentication),
        ("could not read Password", GitErrorKind.Authentication),
        ("Permission denied (", GitErrorKind.Authentication),
        ("Host key verification failed", GitErrorKind.Authentication),
        ("returned error: 401", GitErrorKind.Authentication),
        ("returned error: 403", GitErrorKind.Authentication),
        ("Could not resolve host", GitErrorKind.Network),
        ("Failed to connect", GitErrorKind.Network),
        ("Could not connect", GitErrorKind.Network),
        ("Connection timed out", GitErrorKind.Network),
        ("Connection refused", GitErrorKind.Network),
        ("Repository not found", GitErrorKind.RemoteNotFound),
        ("does not appear to be a git repository", GitErrorKind.RemoteNotFound),
        ("No remote repository specified", GitErrorKind.RemoteNotFound),
        ("No configured push destination", GitErrorKind.RemoteNotFound),
        ("error: branch '", GitErrorKind.Other),
        ("' not found", GitErrorKind.RemoteNotFound),
        ("[rejected]", GitErrorKind.PushRejected),
        ("[remote rejected]", GitErrorKind.PushDeclined),
    ];

    public static GitException Create(GitResult result)
    {
        // Some failures, such as "nothing to commit", are written to standard output.
        var message = WithoutPasswords($"{result.Error}\n{result.Output}".Trim());
        foreach (var (text, kind) in Rules)
        {
            if (message.Contains(text, StringComparison.OrdinalIgnoreCase))
                return new GitException(kind, message) { IsGitOutput = true };
        }
        return message.Length > 0
            ? new GitException(GitErrorKind.Other, message) { IsGitOutput = true }
            : new GitException(GitErrorKind.Other, $"Git failed with exit code {result.ExitCode}.");
    }

    /// <summary>Removes the user name and password from addresses such as https://user:token@host.</summary>
    public static string WithoutPasswords(string text) => UserInfo().Replace(text, "://");

    [GeneratedRegex(@"://[^/\s]+@")]
    private static partial Regex UserInfo();
}
