using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using MyGit.App.Services;
using MyGit.App.Views.Shell;
using MyGit.Infrastructure;
using MyGit.Infrastructure.Dummy;
using MyGit.Presentation;
using MyGit.Presentation.Common;
using MyGit.Presentation.Common.Interfaces;
using MyGit.Presentation.Shell;

namespace MyGit.App;

public partial class App : System.Windows.Application
{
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
        await provider.GetRequiredService<MainViewModel>().StartAsync();
    }
}
