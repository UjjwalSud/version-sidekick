namespace VersionSidekick.Infrastructure.Dummy.Repositories;

/// <summary>Starts with every sample repository, plus one that no longer exists.</summary>
public class DummyRecentRepositories : IRecentRepositories
{
    private readonly List<string> _paths = [.. SampleRepositories.Create().Keys, SampleRepositories.MissingPath];

    public IReadOnlyList<string> GetAll() => [.. _paths];

    public void Add(string path)
    {
        Remove(path);
        _paths.Insert(0, path);
    }

    public void Remove(string path) => _paths.RemoveAll(p => p.Equals(path, StringComparison.OrdinalIgnoreCase));
}
