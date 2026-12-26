namespace VersionSidekick.Application.Repositories;

/// <summary>Recently opened repository paths, newest first.</summary>
public interface IRecentRepositories
{
    IReadOnlyList<string> GetAll();
    void Add(string path);
    void Remove(string path);
}
