namespace VersionSidekick.Infrastructure.Dummy.Repositories;

/// <summary>Starts with every listed sample repository. The last one no longer exists.</summary>
public class DummyRecentRepositories : IRecentRepositories
{
    private readonly List<string> _paths = [.. SampleRepositories.Registered.Select(r => r.Path)];

    public IReadOnlyList<string> GetAll() => [.. _paths];

    public void Add(string path)
    {
        Remove(path);
        _paths.Insert(0, path);
    }

    public void Remove(string path) => _paths.RemoveAll(p => p.Equals(path, StringComparison.OrdinalIgnoreCase));
}
