using Microsoft.Extensions.DependencyInjection;
using VersionSidekick.Infrastructure.Dummy.Branches;
using VersionSidekick.Infrastructure.Dummy.Changes;
using VersionSidekick.Infrastructure.Dummy.Conflicts;
using VersionSidekick.Infrastructure.Dummy.History;
using VersionSidekick.Infrastructure.Dummy.Logs;
using VersionSidekick.Infrastructure.Dummy.Repositories;
using VersionSidekick.Infrastructure.Dummy.SampleData;
using VersionSidekick.Infrastructure.Dummy.Settings;
using VersionSidekick.Infrastructure.Dummy.Stashes;
using VersionSidekick.Infrastructure.Dummy.Sync;
using VersionSidekick.Infrastructure.Dummy.Worktrees;

namespace VersionSidekick.Infrastructure.Dummy;

public static class Startup
{
    /// <summary>Registers the dummy services, which use in-memory sample repositories.</summary>
    public static IServiceCollection AddDummyInfrastructure(this IServiceCollection services) => services
        .AddSingleton(new SampleStore())
        .AddSingleton<IRepositoryService, DummyRepositoryService>()
        .AddSingleton<IChangeService, DummyChangeService>()
        .AddSingleton<IHistoryService, DummyHistoryService>()
        .AddSingleton<IBranchService, DummyBranchService>()
        .AddSingleton<ISyncService, DummySyncService>()
        .AddSingleton<IStashService, DummyStashService>()
        .AddSingleton<IConflictService, DummyConflictService>()
        .AddSingleton<IWorktreeService, DummyWorktreeService>()
        .AddSingleton<IAppLog>(_ => new DummyAppLog(SampleLog.Create()))
        .AddSingleton<ISettingsStore, DummySettingsStore>()
        .AddSingleton<IRecentRepositories, DummyRecentRepositories>();
}
