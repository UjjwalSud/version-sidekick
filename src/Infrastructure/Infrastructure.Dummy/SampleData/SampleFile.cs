namespace VersionSidekick.Infrastructure.Dummy.SampleData;

/// <summary>A changed file together with its diff.</summary>
public record SampleFile(FileChange Change, string Diff, bool Staged = false);
