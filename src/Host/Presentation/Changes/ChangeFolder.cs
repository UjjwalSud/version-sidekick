namespace VersionSidekick.Presentation.Changes;

/// <summary>A folder of a <see cref="ChangeTree"/>.</summary>
/// <param name="Path">From the repository's root, such as "src/Services".</param>
/// <param name="Name">The part that is not in the row above. Holds several names if the folders between contain nothing else.</param>
public record ChangeFolder(string Path, string Name);
