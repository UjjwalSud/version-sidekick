namespace VersionSidekick.Infrastructure.Dummy.SampleData;

/// <summary>A changed file together with its diff, and its contents if it is an image.</summary>
public record SampleFile(FileChange Change, string Diff, bool Staged = false, ImageVersions? Images = null);
