namespace VersionSidekick.Application.Common.Exceptions;

/// <summary>An expected Git failure. The message is Git's own output.</summary>
public class GitException(GitErrorKind kind, string message) : Exception(message)
{
    public GitErrorKind Kind { get; } = kind;
}
