namespace VersionSidekick.Infrastructure.Stashes;

/// <summary>Stash operations using the installed Git.</summary>
public class StashService(GitRunner runner) : GitServiceBase(runner), IStashService
{
    private const int FieldCount = 4;

    public async Task<IReadOnlyList<Stash>> GetStashesAsync(string repository, CancellationToken ct = default)
    {
        var fields = (await RunAsync(repository, ["stash", "list", "-z", "--no-show-signature", "--format=%H%x00%gs%x00%cI%x00%ct"], ct: ct)).Split('\0');
        return [.. fields.Chunk(FieldCount).Where(f => f.Length == FieldCount)
            .Select((f, i) => new Stash(i, f[1], GitDate.Parse(f[2], f[3]), f[0]))];
    }

    public Task<string> GetStashDiffAsync(string repository, Stash stash, CancellationToken ct = default) =>
        ReadDiffAsync(repository, ["stash", "show", "--patch", "--include-untracked", .. DiffOptions, stash.Hash], ct);

    public Task SaveStashAsync(string repository, string message, bool includeUntracked, CancellationToken ct = default)
    {
        string[] untracked = includeUntracked ? ["--include-untracked"] : [];
        return RunAsync(repository, ["stash", "push", "--quiet", .. untracked, "--message", message], ct: ct);
    }

    public async Task ApplyStashAsync(string repository, Stash stash, bool drop, CancellationToken ct = default) =>
        await RunAsync(repository, ["stash", drop ? "pop" : "apply", await FindAsync(repository, stash, ct)], ct: ct);

    public async Task DropStashAsync(string repository, Stash stash, CancellationToken ct = default) =>
        await RunAsync(repository, ["stash", "drop", "--quiet", await FindAsync(repository, stash, ct)], ct: ct);

    /// <summary>Finds the stash by its hash. Its number changes when a stash is added or removed elsewhere, and using an old number could delete the wrong one.</summary>
    private async Task<string> FindAsync(string repository, Stash stash, CancellationToken ct)
    {
        var current = (await GetStashesAsync(repository, ct)).FirstOrDefault(s => s.Hash == stash.Hash)
            ?? throw new GitException(GitErrorKind.Other, "This stash no longer exists.");
        return $"stash@{{{current.Index}}}";
    }
}
