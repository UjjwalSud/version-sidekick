using VersionSidekick.Infrastructure.Branches;
using VersionSidekick.Infrastructure.Changes;
using VersionSidekick.Infrastructure.Common;
using VersionSidekick.Infrastructure.Conflicts;
using VersionSidekick.Infrastructure.History;
using VersionSidekick.Infrastructure.Repositories;
using VersionSidekick.Infrastructure.Stashes;
using VersionSidekick.Infrastructure.Sync;
using VersionSidekick.Infrastructure.Worktrees;

namespace VersionSidekick.Tests.Common;

/// <summary>Base for tests that run every live service on temporary repositories.</summary>
public abstract class LiveServices : IDisposable
{
    protected static GitRunner Runner { get; } = new();

    protected TempRepositories Temp { get; } = new();

    protected RepositoryService Repositories { get; } = new(Runner);

    protected ChangeService Changes { get; } = new(Runner);

    protected HistoryService History { get; } = new(Runner);

    protected BranchService Branches { get; } = new(Runner);

    protected SyncService Sync { get; } = new(Runner);

    protected StashService Stashes { get; } = new(Runner);

    protected ConflictService Conflicts { get; } = new(Runner);

    protected WorktreeService Worktrees { get; } = new(Runner, new RepositoryService(Runner));

    public void Dispose()
    {
        Temp.Dispose();
        GC.SuppressFinalize(this);
    }

    protected async Task<Branch> FindAsync(string repository, string name) => (await Branches.GetBranchesAsync(repository)).Single(b => b.Name == name);

    protected static async Task FailsAsync(GitErrorKind kind, Func<Task> action) =>
        Assert.Equal(kind, (await Assert.ThrowsAsync<GitException>(action)).Kind);

    protected static string ReadFile(string repository, string file) => File.ReadAllText(Path.Combine(repository, file));

    protected async Task<(int, int)> CountsAsync(string repository)
    {
        var status = await Repositories.GetStatusAsync(repository);
        return (status.Ahead, status.Behind);
    }

    /// <summary>Both sides have one new commit, and the local side has already fetched.</summary>
    protected async Task<string> DivergeAsync(string mine, string theirs)
    {
        var (_, local, other) = await Temp.CreateWithRemoteAsync();
        await TempRepositories.CommitFileAsync(other, theirs, "theirs\n", "Theirs");
        await TempRepositories.GitAsync(other, "push");
        await TempRepositories.CommitFileAsync(local, mine, "mine\n", "Mine");
        await Sync.FetchAsync(local);
        return local;
    }
}
