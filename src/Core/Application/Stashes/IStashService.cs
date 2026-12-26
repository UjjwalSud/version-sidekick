namespace VersionSidekick.Application.Stashes;

/// <summary>Sets changes aside and restores them. Failures raise <see cref="GitException"/>.</summary>
public interface IStashService
{
    Task<IReadOnlyList<Stash>> GetStashesAsync(string repository, CancellationToken ct = default);
    Task<string> GetStashDiffAsync(string repository, Stash stash, CancellationToken ct = default);
    Task SaveStashAsync(string repository, string message, bool includeUntracked, CancellationToken ct = default);
    Task ApplyStashAsync(string repository, Stash stash, bool drop, CancellationToken ct = default);
    Task DropStashAsync(string repository, Stash stash, CancellationToken ct = default);
}
