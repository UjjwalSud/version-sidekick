namespace VersionSidekick.Infrastructure.Dummy.SampleData;

/// <summary>An in-memory repository.</summary>
public class SampleRepository
{
    public required SampleBranch Current { get; set; }
    public List<SampleBranch> Locals { get; } = [];
    public List<SampleBranch> Remotes { get; } = [];
    public List<SampleFile> Files { get; } = [];
    public List<SampleStash> Stashes { get; } = [];
    public bool MergeInProgress { get; set; }

    /// <summary>Commits on the server's main branch that the next fetch brings in, newest first.</summary>
    public List<SampleCommit> NotFetched { get; } = [];

    public bool HasRemote { get; init; } = true;

    /// <summary>When set, every network operation fails with this error.</summary>
    public GitException? RemoteError { get; init; }

    public SampleBranch? Upstream => Remotes.Find(b => b.Name == Current.Upstream);
}
