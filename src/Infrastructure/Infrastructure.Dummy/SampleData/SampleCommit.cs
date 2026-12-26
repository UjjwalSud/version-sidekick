namespace MyGit.Infrastructure.Dummy.SampleData;

public record SampleCommit(Commit Info, IReadOnlyList<SampleFile> Files);
