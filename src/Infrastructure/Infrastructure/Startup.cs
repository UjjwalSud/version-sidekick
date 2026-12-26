using Microsoft.Extensions.DependencyInjection;
using MyGit.Infrastructure.Branches;
using MyGit.Infrastructure.Changes;
using MyGit.Infrastructure.Conflicts;
using MyGit.Infrastructure.History;
using MyGit.Infrastructure.Repositories;
using MyGit.Infrastructure.Settings;
using MyGit.Infrastructure.Stashes;
using MyGit.Infrastructure.Sync;

namespace MyGit.Infrastructure;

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
        .AddSingleton<ISettingsStore>(_ => new SettingsStore(SettingsStore.DefaultFile))
        .AddSingleton<IRecentRepositories, RecentRepositories>();
}
