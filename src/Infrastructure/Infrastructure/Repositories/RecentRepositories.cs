namespace MyGit.Infrastructure.Repositories;

/// <summary>Recent repositories for this session. Saving them arrives in Phase 3.</summary>
public class RecentRepositories : IRecentRepositories
{
    private readonly List<string> _paths = [];

    public IReadOnlyList<string> GetAll() => [.. _paths];

    public void Add(string path)
    {
        Remove(path);
        _paths.Insert(0, path);
    }

    public void Remove(string path) => _paths.RemoveAll(p => p.Equals(path, StringComparison.OrdinalIgnoreCase));
}
