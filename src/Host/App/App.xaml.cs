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
        var dummy = e.Args.Contains("--dummy");
        var services = new ServiceCollection()
            .AddPresentation()
            .AddSingleton<IDialogService, DialogService>()
            .AddSingleton<IShellService, ShellService>()
            .AddSingleton<IThemeService, ThemeService>()
            .AddSingleton(new ProviderInfo(dummy ? "Dummy data" : "Live Git"))
            .AddSingleton<MainWindow>();
        if (dummy) services.AddDummyInfrastructure();
        else services.AddInfrastructure();

        var provider = services.BuildServiceProvider();
        provider.GetRequiredService<MainWindow>().Show();
        _main = provider.GetRequiredService<MainViewModel>();
        await _main.StartAsync();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _main?.SaveLayout();
        base.OnExit(e);
    }
}
