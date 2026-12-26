namespace VersionSidekick.Infrastructure.Repositories;

/// <summary>Recently opened repositories, kept in the settings.</summary>
public class RecentRepositories(ISettingsStore settings) : IRecentRepositories
{
    private const int Limit = 20;

    public IReadOnlyList<string> GetAll() => settings.Current.RecentRepositories;

    public void Add(string path) => Save([path, .. Without(path).Take(Limit - 1)]);

    public void Remove(string path) => Save([.. Without(path)]);

    private IEnumerable<string> Without(string path) => GetAll().Where(p => !p.Equals(path, StringComparison.OrdinalIgnoreCase));

    private void Save(IReadOnlyList<string> paths) => settings.Update(s => s with { RecentRepositories = paths });
}
