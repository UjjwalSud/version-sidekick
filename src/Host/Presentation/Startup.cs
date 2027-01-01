using Microsoft.Extensions.DependencyInjection;
using VersionSidekick.Presentation.Shell;

namespace VersionSidekick.Presentation;

public static class Startup
{
    /// <summary>Registers the ViewModels. The app must also register the dialog, shell and theme services, and one provider.</summary>
    public static IServiceCollection AddPresentation(this IServiceCollection services) => services
        .AddSingleton<OutputViewModel>()
        .AddSingleton<RepositorySession>()
        .AddSingleton<DiffSettings>()
        .AddSingleton<ChangesViewModel>()
        .AddSingleton<BranchesViewModel>()
        .AddSingleton<SyncViewModel>()
        .AddSingleton<HistoryViewModel>()
        .AddSingleton<WorkingTreeViewModel>()
        .AddSingleton<StashesViewModel>()
        .AddSingleton<WorkspaceList>()
        .AddSingleton<RepositoriesViewModel>()
        .AddSingleton<WorktreesViewModel>()
        .AddSingleton<SettingsViewModel>()
        .AddSingleton<LogsViewModel>()
        .AddSingleton<ExplorerViewModel>()
        .AddSingleton<MainViewModel>();
}
