namespace VersionSidekick.Infrastructure.Dummy.SampleData;

public class SampleBranch(string name, IEnumerable<SampleCommit> commits, string? upstream = null)
{
    public string Name { get; } = name;
    public string? Upstream { get; set; } = upstream;

    /// <summary>Newest first.</summary>
    public List<SampleCommit> Commits { get; } = [.. commits];

    /// <summary>Switching to this branch fails while there are uncommitted changes.</summary>
    public bool ClashesWithChanges { get; init; }

    public List<SampleCommit> MissingFrom(params IEnumerable<SampleBranch> others)
    {
        var known = others.SelectMany(b => b.Commits).Select(c => c.Info.Hash).ToHashSet();
        return [.. Commits.Where(c => !known.Contains(c.Info.Hash))];
    }
}
