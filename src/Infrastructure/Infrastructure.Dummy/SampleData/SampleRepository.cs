namespace VersionSidekick.Infrastructure.Dummy.SampleData;

/// <summary>An in-memory repository.</summary>
public class SampleRepository
{
    public required SampleBranch Current { get; set; }
    public List<SampleBranch> Locals { get; private init; } = [];
    public List<SampleBranch> Remotes { get; private init; } = [];
    public List<SampleFile> Files { get; } = [];
    public List<SampleStash> Stashes { get; private init; } = [];
    public bool MergeInProgress { get; set; }

    /// <summary>Commits on the server's main branch that the next fetch brings in, newest first.</summary>
    public List<SampleCommit> NotFetched { get; private init; } = [];

    public bool HasRemote { get; init; } = true;

    /// <summary>When set, every network operation fails with this error.</summary>
    public GitException? RemoteError { get; init; }

    /// <summary>For a worktree, the folder of the repository it belongs to.</summary>
    public string? Original { get; private init; }

    public SampleBranch? Upstream => Remotes.Find(b => b.Name == Current.Upstream);

    /// <summary>Without an upstream, these are the commits on no remote branch.</summary>
    public List<SampleCommit> Outgoing => Upstream is { } upstream ? Current.MissingFrom(upstream) : HasRemote ? Current.MissingFrom(Remotes) : [];

    /// <summary>A second folder with files of its own, which shares everything else.</summary>
    public SampleRepository CreateWorktree(SampleBranch branch, string original) => new()
    {
        Current = branch,
        Original = original,
        Locals = Locals,
        Remotes = Remotes,
        Stashes = Stashes,
        NotFetched = NotFetched,
        HasRemote = HasRemote,
        RemoteError = RemoteError,
    };
}
