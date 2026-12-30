namespace VersionSidekick.Presentation.Repositories;

/// <summary>The user's repositories and the folders they are shown in, saved in the settings. Never touches anything on disk.</summary>
public class WorkspaceList(ISettingsStore settings, IRecentRepositories recent)
{
    /// <summary>Raised after every change, with false if it could not be saved.</summary>
    public event Action<bool>? Changed;

    public IReadOnlyList<RegisteredRepository> GetAll() => Read(settings.Current).Repositories;

    /// <summary>The names of all folders in the user's order, empty ones included.</summary>
    public IReadOnlyList<string> GetFolders() => Read(settings.Current).Folders;

    /// <summary>Picks up what other windows have saved. Call before showing the list.</summary>
    public void Reload() => settings.Update(s => s);

    public bool Contains(string path) => GetAll().Any(r => IsSame(r.Path, path));

    /// <summary>Adds the repositories that are not listed yet. The paths must be root folders.</summary>
    public void Add(IReadOnlyList<string> paths, string? folder = null) => Update(content =>
    {
        var added = paths.Where(p => !content.Repositories.Any(r => IsSame(r.Path, p))).Select(p => new RegisteredRepository(p, FindName(content.Folders, folder)));
        return content with { Repositories = [.. content.Repositories, .. added] };
    });

    /// <summary>Takes the repository off this list and the recent list. Nothing on disk changes.</summary>
    public void Remove(string path)
    {
        recent.Remove(path);
        UpdateList(list => [.. list.Where(r => !IsSame(r.Path, path))]);
    }

    /// <summary>
    /// Moves the repository to a folder, or out of its folder if null, and in front of another repository, or to the end if null.
    /// Does nothing if either repository is not listed any more.
    /// </summary>
    public void Move(string path, string? folder, string? before) => Update(content =>
    {
        var list = content.Repositories.ToList();
        var moved = list.Find(r => IsSame(r.Path, path));
        if (moved is null || IsSame(path, before)) return content;
        list.Remove(moved);
        var place = before is null ? list.Count : list.FindIndex(r => IsSame(r.Path, before));
        if (place < 0) return content;
        list.Insert(place, moved with { Group = FindName(content.Folders, folder) });
        return content with { Repositories = list };
    });

    /// <summary>Moves the repository down in its folder by the given number of places, or up if negative.</summary>
    public void MoveBy(string path, int places)
    {
        var siblings = GetSiblings(path);
        if (!CanMoveBy(path, places)) return;
        var place = siblings.FindIndex(r => IsSame(r.Path, path));
        Move(path, siblings[place].Group, siblings.ElementAtOrDefault(place + places + (places > 0 ? 1 : 0))?.Path);
    }

    public bool CanMoveBy(string path, int places) => IsPlace(GetSiblings(path), r => IsSame(r.Path, path), places);

    public void SetFavourite(string path, bool value) => Change(path, r => r with { IsFavourite = value });

    public void SetPinned(string path, bool value) => Change(path, r => r with { IsPinned = value });

    /// <summary>Returns false if there is a folder of that name.</summary>
    public bool AddFolder(string name)
    {
        if (GetFolders().Any(f => IsSame(f, name.Trim()))) return false;
        Update(content => content with { Folders = [.. content.Folders, name.Trim()] });
        return true;
    }

    /// <summary>Renames a folder, joining it with another one of that name.</summary>
    public void RenameFolder(string folder, string name) => Update(content =>
    {
        // Only another folder's spelling counts, so that the letter case of this one can be changed.
        var newName = FindName([.. content.Folders.Where(f => !IsSame(f, folder))], name)!;
        return new Content([.. content.Folders.Select(f => IsSame(f, folder) ? newName : f)], SetFolder(content.Repositories, folder, newName));
    });

    /// <summary>Removes a folder. Its repositories stay in the list.</summary>
    public void RemoveFolder(string folder) =>
        Update(content => new Content([.. content.Folders.Where(f => !IsSame(f, folder))], SetFolder(content.Repositories, folder, null)));

    /// <summary>Moves a folder in front of another one, or to the end if null. Does nothing if either does not exist any more.</summary>
    public void MoveFolder(string folder, string? before) => Update(content =>
    {
        var folders = content.Folders.ToList();
        var moved = folders.Find(f => IsSame(f, folder));
        if (moved is null || IsSame(folder, before)) return content;
        folders.Remove(moved);
        var place = before is null ? folders.Count : folders.FindIndex(f => IsSame(f, before));
        if (place < 0) return content;
        folders.Insert(place, moved);
        return content with { Folders = folders };
    });

    /// <summary>Moves a folder down by the given number of places, or up if negative.</summary>
    public void MoveFolderBy(string folder, int places)
    {
        if (!CanMoveFolderBy(folder, places)) return;
        var folders = GetFolders().ToList();
        MoveFolder(folder, folders.ElementAtOrDefault(folders.FindIndex(f => IsSame(f, folder)) + places + (places > 0 ? 1 : 0)));
    }

    public bool CanMoveFolderBy(string folder, int places) => IsPlace(GetFolders(), f => IsSame(f, folder), places);

    /// <summary>Points an entry to the repository's new folder on disk, keeping what the user chose for it.</summary>
    public void Relocate(string path, string newPath)
    {
        if (!IsSame(path, newPath)) recent.Remove(path);
        Change(path, r => r with { Path = newPath });
    }

    private static bool IsSame(string? first, string? second) => string.Equals(first, second, StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether there is a place that far below the item, or above it if negative.</summary>
    private static bool IsPlace<T>(IReadOnlyList<T> items, Predicate<T> isItem, int places)
    {
        var place = items.ToList().FindIndex(isItem);
        return place >= 0 && place + places >= 0 && place + places < items.Count;
    }

    /// <summary>Folders that differ only in letter case are the same folder.</summary>
    private static string? FindName(IReadOnlyList<string> folders, string? name)
    {
        name = name?.Trim();
        return string.IsNullOrEmpty(name) ? null : folders.FirstOrDefault(f => IsSame(f, name)) ?? name;
    }

    private static List<RegisteredRepository> SetFolder(IReadOnlyList<RegisteredRepository> list, string folder, string? newFolder) =>
        [.. list.Select(r => IsSame(r.Group, folder) ? r with { Group = newFolder } : r)];

    /// <summary>The repositories in the same folder, or an empty list if this one is not listed.</summary>
    private List<RegisteredRepository> GetSiblings(string path)
    {
        var list = GetAll();
        return list.FirstOrDefault(r => IsSame(r.Path, path)) is { } entry ? [.. list.Where(r => IsSame(r.Group, entry.Group))] : [];
    }

    private void Change(string path, Func<RegisteredRepository, RegisteredRepository> change) =>
        UpdateList(list => [.. list.Select(r => IsSame(r.Path, path) ? change(r) : r)]);

    private void UpdateList(Func<IReadOnlyList<RegisteredRepository>, IReadOnlyList<RegisteredRepository>> change) =>
        Update(content => content with { Repositories = change(content.Repositories) });

    private void Update(Func<Content, Content> change)
    {
        var saved = settings.Update(s =>
        {
            var content = AddMissingFolders(change(Read(s)));
            return s with { Folders = content.Folders, Repositories = content.Repositories };
        });
        Changed?.Invoke(saved);
    }

    /// <summary>The first time, the list starts with the recent repositories.</summary>
    private Content Read(AppSettings current) => AddMissingFolders(new Content(current.Folders,
        [.. (current.Repositories ?? [.. recent.GetAll().Select(p => new RegisteredRepository(p))]).DistinctBy(r => r.Path, StringComparer.OrdinalIgnoreCase)]));

    /// <summary>Adds the folders that only the repositories know, such as those saved by an earlier version, sorted by name.</summary>
    private static Content AddMissingFolders(Content content) => content with
    {
        Folders = [.. content.Folders.Concat(content.Repositories.Select(r => r.Group).OfType<string>().Except(content.Folders, StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.CurrentCultureIgnoreCase)).Distinct(StringComparer.OrdinalIgnoreCase)],
    };

    private sealed record Content(IReadOnlyList<string> Folders, IReadOnlyList<RegisteredRepository> Repositories);
}
