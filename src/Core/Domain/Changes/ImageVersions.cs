namespace VersionSidekick.Domain.Changes;

/// <summary>The contents of an image file before and after a change. Null where the file does not exist.</summary>
public record ImageVersions(byte[]? Before, byte[]? After);
