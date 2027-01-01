namespace VersionSidekick.Domain.Changes;

/// <summary>What is too large to compare. Services stop reading there, so that one huge file does not fill the memory.</summary>
public static class DiffLimits
{
    /// <summary>In characters. A longer comparison is cut off somewhere after this, and is not shown.</summary>
    public const int MaxText = 5_000_000;

    /// <summary>In bytes.</summary>
    public const int MaxImage = 50 * 1024 * 1024;
}
