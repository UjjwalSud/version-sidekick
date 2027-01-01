namespace VersionSidekick.Application.Common.Exceptions;

/// <summary>An expected failure. The message is Git's own output, or explains what stopped the app from running Git.</summary>
public class GitException(GitErrorKind kind, string message) : Exception(message)
{
    public GitErrorKind Kind { get; } = kind;

    /// <summary>Whether the message is the output of Git, which can also contain what hooks and servers print.</summary>
    public bool IsGitOutput { get; init; }
}
