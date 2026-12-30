namespace VersionSidekick.Infrastructure.Dummy.Common;

/// <summary>
/// Holds the sample repositories, shared by every dummy service so that an action in one is visible in the others.
/// Short delays make loading states visible; tests turn them off.
/// </summary>
public class SampleStore(bool simulateDelays = true)
{
    private readonly Dictionary<string, SampleRepository> _repositories = SampleRepositories.Create();

    public bool SimulateDelays { get; } = simulateDelays;

    public SampleRepository Find(string path) => _repositories.TryGetValue(path, out var repo)
        ? repo
        : throw new GitException(GitErrorKind.FolderNotFound, $"'{path}' is not one of the sample repositories.");

    public bool TryAdd(string path, SampleRepository repository) => _repositories.TryAdd(path, repository);

    public void Remove(string path) => _repositories.Remove(path);

    public IEnumerable<string> GetFolders() => _repositories.Keys;

    /// <summary>The folder that has the branch checked out, or null.</summary>
    public string? FindFolder(SampleRepository repository, SampleBranch branch) =>
        _repositories.FirstOrDefault(r => r.Value.Locals == repository.Locals && r.Value.Current == branch).Key;
}
