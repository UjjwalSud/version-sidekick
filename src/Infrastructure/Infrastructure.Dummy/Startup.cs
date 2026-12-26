using Microsoft.Extensions.DependencyInjection;
using MyGit.Infrastructure.Dummy.Branches;
using MyGit.Infrastructure.Dummy.Changes;
using MyGit.Infrastructure.Dummy.Conflicts;
using MyGit.Infrastructure.Dummy.History;
using MyGit.Infrastructure.Dummy.Repositories;
using MyGit.Infrastructure.Dummy.Settings;
using MyGit.Infrastructure.Dummy.Stashes;
using MyGit.Infrastructure.Dummy.Sync;

namespace MyGit.Infrastructure.Dummy;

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
        .AddSingleton<ISettingsStore, DummySettingsStore>()
        .AddSingleton<IRecentRepositories, DummyRecentRepositories>();
}
