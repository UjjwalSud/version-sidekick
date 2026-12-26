namespace VersionSidekick.Infrastructure.Dummy.Stashes;

/// <summary>Stash operations on the in-memory sample repositories.</summary>
public class DummyStashService(SampleStore store) : DummyServiceBase(store), IStashService
{
    public async Task<IReadOnlyList<Stash>> GetStashesAsync(string repository, CancellationToken ct = default)
    {
        await LocalAsync(ct);
        return [.. Find(repository).Stashes.Select((s, i) => new Stash(i, s.Message, s.Date))];
    }

    public async Task<string> GetStashDiffAsync(string repository, Stash stash, CancellationToken ct = default)
    {
        await LocalAsync(ct);
        return string.Concat(FindStash(Find(repository), stash).Files.Select(f => f.Diff));
    }

    public async Task SaveStashAsync(string repository, string message, bool includeUntracked, CancellationToken ct = default)
    {
        await LocalAsync(ct);
        var repo = Find(repository);
        var files = repo.Files.Where(f => includeUntracked || f.Change.Kind != ChangeKind.Untracked).ToList();
        if (files.Count == 0) return;
        repo.Stashes.Insert(0, new SampleStash(message, DateTimeOffset.Now, files));
        repo.Files.RemoveAll(files.Contains);
    }

    public async Task ApplyStashAsync(string repository, Stash stash, bool drop, CancellationToken ct = default)
    {
        await LocalAsync(ct);
        var repo = Find(repository);
        var saved = FindStash(repo, stash);
        if (saved.Files.Any(f => repo.Files.Exists(existing => existing.Change.Path == f.Change.Path)))
            throw new GitException(GitErrorKind.WouldOverwriteChanges, "error: Your local changes to the following files would be overwritten by merge");
        repo.Files.AddRange(saved.Files.Select(f => f.Staged ? Restage(f, false) : f));
        if (drop) repo.Stashes.Remove(saved);
    }

    public async Task DropStashAsync(string repository, Stash stash, CancellationToken ct = default)
    {
        await LocalAsync(ct);
        var repo = Find(repository);
        repo.Stashes.Remove(FindStash(repo, stash));
    }

    private static SampleStash FindStash(SampleRepository repo, Stash stash) => repo.Stashes.ElementAtOrDefault(stash.Index)
        ?? throw new GitException(GitErrorKind.Other, $"error: stash@{{{stash.Index}}} is not a valid reference");
}
