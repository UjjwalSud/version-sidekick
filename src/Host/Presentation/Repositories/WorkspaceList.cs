namespace VersionSidekick.Presentation.Repositories;

/// <summary>The user's repository list, saved in the settings. Never touches a repository's files.</summary>
public class WorkspaceList(ISettingsStore settings, IRecentRepositories recent)
{
    /// <summary>Raised after every change, with false if it could not be saved.</summary>
    public event Action<bool>? Changed;

    public IReadOnlyList<RegisteredRepository> GetAll() => Read(settings.Current);

    /// <summary>Picks up what other windows have saved. Call before showing the list.</summary>
    public void Reload() => settings.Update(s => s);

    public IReadOnlyList<string> GetGroups() =>
        [.. GetAll().Select(r => r.Group).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.CurrentCultureIgnoreCase)];

    public bool Contains(string path) => GetAll().Any(r => IsSame(r.Path, path));

    /// <summary>Adds the repositories that are not listed yet. The paths must be root folders.</summary>
    public void Add(IReadOnlyList<string> paths, string? group = null) =>
        Update(list => [.. list, .. paths.Where(p => !list.Any(r => IsSame(r.Path, p))).Select(p => new RegisteredRepository(p, FindName(list, group)))]);

    /// <summary>Takes the repository off this list and the recent list. Nothing on disk changes.</summary>
    public void Remove(string path)
    {
        recent.Remove(path);
        Update(list => [.. list.Where(r => !IsSame(r.Path, path))]);
    }

    public void SetFavourite(string path, bool value) => Change(path, r => r with { IsFavourite = value });

    public void SetPinned(string path, bool value) => Change(path, r => r with { IsPinned = value });

    /// <summary>Moves the repository to a group, or to none if null.</summary>
    public void SetGroup(string path, string? group) =>
        Update(list => [.. list.Select(r => IsSame(r.Path, path) ? r with { Group = FindName(list, group) } : r)]);

    /// <summary>Renames a group, joining it with an existing one of that name. Null removes the group and keeps its repositories.</summary>
    public void RenameGroup(string group, string? name) => Update(list =>
    {
        // Only another group's spelling counts, so that the letter case of this one can be changed.
        var newName = FindName([.. list.Where(r => !IsSame(r.Group, group))], name);
        return [.. list.Select(r => IsSame(r.Group, group) ? r with { Group = newName } : r)];
    });

    /// <summary>Points an entry to the repository's new folder, keeping what the user chose for it.</summary>
    public void Relocate(string path, string newPath)
    {
        if (!IsSame(path, newPath)) recent.Remove(path);
        Change(path, r => r with { Path = newPath });
    }

    private static bool IsSame(string? first, string? second) => string.Equals(first, second, StringComparison.OrdinalIgnoreCase);

    /// <summary>Groups that differ only in letter case are the same group.</summary>
    private static string? FindName(IReadOnlyList<RegisteredRepository> list, string? group)
    {
        group = group?.Trim();
        return string.IsNullOrEmpty(group) ? null : list.FirstOrDefault(r => IsSame(r.Group, group))?.Group ?? group;
    }

    private void Change(string path, Func<RegisteredRepository, RegisteredRepository> change) =>
        Update(list => [.. list.Select(r => IsSame(r.Path, path) ? change(r) : r)]);

    private void Update(Func<IReadOnlyList<RegisteredRepository>, IReadOnlyList<RegisteredRepository>> change)
    {
        var saved = settings.Update(s => s with { Repositories = change(Read(s)) });
        Changed?.Invoke(saved);
    }

    /// <summary>The first time, the list starts with the recent repositories.</summary>
    private IReadOnlyList<RegisteredRepository> Read(AppSettings current) =>
        [.. (current.Repositories ?? [.. recent.GetAll().Select(p => new RegisteredRepository(p))]).DistinctBy(r => r.Path, StringComparer.OrdinalIgnoreCase)];
}
