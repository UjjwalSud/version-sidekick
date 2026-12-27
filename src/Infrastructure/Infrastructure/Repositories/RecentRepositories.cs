namespace VersionSidekick.Infrastructure.Repositories;

/// <summary>Recently opened repositories, kept in the settings.</summary>
public class RecentRepositories(ISettingsStore settings) : IRecentRepositories
{
    private const int Limit = 20;

    public IReadOnlyList<string> GetAll() => settings.Current.RecentRepositories;

    public void Add(string path) => settings.Update(s => s with { RecentRepositories = [path, .. Without(s, path).Take(Limit - 1)] });

    public void Remove(string path) => settings.Update(s => s with { RecentRepositories = [.. Without(s, path)] });

    private static IEnumerable<string> Without(AppSettings current, string path) =>
        current.RecentRepositories.Where(p => !p.Equals(path, StringComparison.OrdinalIgnoreCase));
}
