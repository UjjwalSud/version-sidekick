namespace VersionSidekick.Infrastructure.Conflicts;

/// <summary>Conflict resolution using the installed Git.</summary>
public class ConflictService(GitRunner runner) : GitServiceBase(runner), IConflictService
{
    public async Task ResolveConflictAsync(string repository, FileChange file, ConflictSide side, CancellationToken ct = default)
    {
        // Each version of a conflicted file is listed as "<mode> <hash> <stage>\t<path>". A side that deleted the file is not listed.
        var stage = side == ConflictSide.Ours ? " 2\t" : " 3\t";
        var versions = await RunAsync(repository, ["ls-files", "--unmerged", "-z", "--", file.Path], ct: ct);
        if (!versions.Split('\0').Any(v => v.Contains(stage)))
        {
            await RunAsync(repository, ["rm", "--force", "--quiet", "--", file.Path], ct: ct);
            return;
        }
        await RunAsync(repository, ["checkout", side == ConflictSide.Ours ? "--ours" : "--theirs", "--", file.Path], ct: ct);
        await RunAsync(repository, ["add", "--", file.Path], ct: ct);
    }

    public Task ContinueAsync(string repository, PausedOperation operation, CancellationToken ct = default) =>
        RunAsync(repository, [Command(operation), "--continue"], ct: ct);

    public Task AbortAsync(string repository, PausedOperation operation, CancellationToken ct = default) =>
        RunAsync(repository, [Command(operation), "--abort"], ct: ct);

    private static string Command(PausedOperation operation) => operation switch
    {
        PausedOperation.Rebase => "rebase",
        PausedOperation.CherryPick => "cherry-pick",
        PausedOperation.Revert => "revert",
        _ => "merge",
    };
}
