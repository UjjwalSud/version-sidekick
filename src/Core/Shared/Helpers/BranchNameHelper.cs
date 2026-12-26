namespace VersionSidekick.Shared.Helpers;

public static class BranchNameHelper
{
    /// <summary>Removes the remote's name: "origin/feature/one" becomes "feature/one".</summary>
    public static string WithoutRemote(string remoteBranch) => remoteBranch[(remoteBranch.IndexOf('/') + 1)..];
}
