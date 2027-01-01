using Microsoft.Extensions.DependencyInjection;
using VersionSidekick.Infrastructure.Branches;
using VersionSidekick.Infrastructure.Changes;
using VersionSidekick.Infrastructure.Conflicts;
using VersionSidekick.Infrastructure.History;
using VersionSidekick.Infrastructure.Logs;
using VersionSidekick.Infrastructure.Repositories;
using VersionSidekick.Infrastructure.Settings;
using VersionSidekick.Infrastructure.Stashes;
using VersionSidekick.Infrastructure.Sync;
using VersionSidekick.Infrastructure.Worktrees;

namespace VersionSidekick.Infrastructure;

public static class Startup
{
    /// <summary>Registers the live services, which run the installed Git.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services) => services
        .AddSingleton<GitRunner>()
        .AddSingleton<IRepositoryService, RepositoryService>()
        .AddSingleton<IChangeService, ChangeService>()
        .AddSingleton<IHistoryService, HistoryService>()
        .AddSingleton<IBranchService, BranchService>()
        .AddSingleton<ISyncService, SyncService>()
        .AddSingleton<IStashService, StashService>()
        .AddSingleton<IConflictService, ConflictService>()
        .AddSingleton<IWorktreeService, WorktreeService>()
        .AddSingleton<IAppLog>(_ => new AppLog(Path.Combine(DataFolder.Find(), "Logs")))
        .AddSingleton<ISettingsStore>(p => new SettingsStore(Path.Combine(DataFolder.Find(), "settings.json"), p.GetRequiredService<IAppLog>()))
        .AddSingleton<IRecentRepositories, RecentRepositories>();
}
