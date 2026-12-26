namespace MyGit.Infrastructure.Common;

/// <summary>Turns Git's error text into a category. The first match wins, so order matters.</summary>
public static class GitErrors
{
    private static readonly (string Text, GitErrorKind Kind)[] Rules =
    [
        ("dubious ownership", GitErrorKind.UnsafeRepository),
        ("not a git repository", GitErrorKind.NotARepository),
        (".lock': File exists", GitErrorKind.RepositoryLocked),
        ("Please tell me who you are", GitErrorKind.MissingIdentity),
        ("unable to auto-detect email address", GitErrorKind.MissingIdentity),
        ("nothing to commit", GitErrorKind.NothingToCommit),
        ("no changes added to commit", GitErrorKind.NothingToCommit),
        ("nothing added to commit", GitErrorKind.NothingToCommit),
        ("no upstream", GitErrorKind.NoUpstream),
        ("There is no tracking information", GitErrorKind.NoUpstream),
        ("HEAD does not point to a branch", GitErrorKind.NoUpstream),
        ("You are not currently on a branch", GitErrorKind.NoUpstream),
        ("would be overwritten", GitErrorKind.WouldOverwriteChanges),
        ("CONFLICT (", GitErrorKind.Conflict),
        ("unmerged files", GitErrorKind.Conflict),
        ("not fully merged", GitErrorKind.BranchNotMerged),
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
        ("' not found", GitErrorKind.RemoteNotFound),
        ("[rejected]", GitErrorKind.PushRejected),
        ("[remote rejected]", GitErrorKind.PushRejected),
    ];

    public static GitException Create(GitResult result)
    {
        // Some failures, such as "nothing to commit", are written to standard output.
        var message = $"{result.Error}\n{result.Output}".Trim();
        foreach (var (text, kind) in Rules)
        {
            if (message.Contains(text, StringComparison.OrdinalIgnoreCase))
                return new GitException(kind, message);
        }
        return new GitException(GitErrorKind.Other, message.Length > 0 ? message : $"Git failed with exit code {result.ExitCode}.");
    }
}
