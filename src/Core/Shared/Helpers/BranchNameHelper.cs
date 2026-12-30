namespace VersionSidekick.Shared.Helpers;

public static class BranchNameHelper
{
    /// <summary>Removes the remote's name: "origin/feature/one" becomes "feature/one".</summary>
    public static string WithoutRemote(string remoteBranch) => remoteBranch[(remoteBranch.IndexOf('/') + 1)..];

    /// <summary>A name that Windows allows for a folder: "feature/one" becomes "feature-one".</summary>
    public static string ToFolderName(string branch) => string.Join('-', branch.Trim().Split(Path.GetInvalidFileNameChars()));
}
