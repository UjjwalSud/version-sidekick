namespace MyGit.Infrastructure.Stashes;

/// <summary>Stash operations using the installed Git.</summary>
public class StashService(GitRunner runner) : GitServiceBase(runner), IStashService
{
    public Task<IReadOnlyList<Stash>> GetStashesAsync(string repository, CancellationToken ct = default) => throw Phase3();
    public Task<string> GetStashDiffAsync(string repository, Stash stash, CancellationToken ct = default) => throw Phase3();
    public Task SaveStashAsync(string repository, string message, bool includeUntracked, CancellationToken ct = default) => throw Phase3();
    public Task ApplyStashAsync(string repository, Stash stash, bool drop, CancellationToken ct = default) => throw Phase3();
    public Task DropStashAsync(string repository, Stash stash, CancellationToken ct = default) => throw Phase3();
}
