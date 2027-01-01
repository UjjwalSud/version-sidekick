namespace VersionSidekick.Domain.Changes;

/// <summary>The contents of an image file before and after a change. Null where the file does not exist.</summary>
public record ImageVersions(byte[]? Before, byte[]? After)
{
    /// <summary>Stands for an image above <see cref="DiffLimits.MaxImage"/>, which is not read. Compare by reference.</summary>
    public static byte[] TooLarge { get; } = new byte[1];
}
