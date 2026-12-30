using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using VersionSidekick.App.Services;
using VersionSidekick.App.Views.Shell;
using VersionSidekick.Infrastructure;
using VersionSidekick.Infrastructure.Dummy;
using VersionSidekick.Presentation;
using VersionSidekick.Presentation.Common;
using VersionSidekick.Presentation.Common.Interfaces;
using VersionSidekick.Presentation.Shell;

namespace VersionSidekick.App;

public partial class App : System.Windows.Application
{
    private MainViewModel? _main;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // The only place that knows which provider is active.
        var options = StartOptions.Parse(e.Args);
        // Windows does not let a folder be removed while a program works in it.
        Environment.CurrentDirectory = AppContext.BaseDirectory;
        var services = new ServiceCollection()
            .AddPresentation()
            .AddSingleton<IDialogService, DialogService>()
            .AddSingleton<IShellService>(_ => new ShellService(canOpenWindows: !options.IsDummy))
            .AddSingleton<IThemeService, ThemeService>()
            .AddSingleton<IExplorerMenu>(_ => new ExplorerMenu(ExplorerMenu.UserFolders, Environment.ProcessPath!))
            .AddSingleton(new ProviderInfo(options.IsDummy ? "Dummy data" : "Live Git"))
            .AddSingleton<MainWindow>();
        if (options.IsDummy) services.AddDummyInfrastructure();
        else services.AddInfrastructure();

        var provider = services.BuildServiceProvider();
        provider.GetRequiredService<MainWindow>().Show();
        _main = provider.GetRequiredService<MainViewModel>();
        await _main.StartAsync(options.Folder);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _main?.SaveLayout();
        base.OnExit(e);
    }
}
