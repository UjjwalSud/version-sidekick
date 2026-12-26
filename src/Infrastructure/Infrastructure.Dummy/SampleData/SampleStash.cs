namespace VersionSidekick.Infrastructure.Dummy.SampleData;

public record SampleStash(string Message, DateTimeOffset Date, IReadOnlyList<SampleFile> Files);
