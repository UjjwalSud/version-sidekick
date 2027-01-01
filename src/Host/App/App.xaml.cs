using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using VersionSidekick.App.Behaviors;
using VersionSidekick.App.Services;
using VersionSidekick.App.Views.Shell;
using VersionSidekick.Application.Logs;
using VersionSidekick.Domain.Enums.Logs;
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
    private IAppLog? _log;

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
            .AddSingleton<IShellService>(p => new ShellService(canOpenWindows: !options.IsDummy, p.GetRequiredService<IAppLog>()))
            .AddSingleton<IThemeService, ThemeService>()
            .AddSingleton<IExplorerMenu>(p => new ExplorerMenu(ExplorerMenu.UserFolders, Environment.ProcessPath!, p.GetRequiredService<IAppLog>()))
            .AddSingleton<ErrorHandler>()
            .AddSingleton(new ProviderInfo(options.IsDummy ? "Dummy data" : "Live Git"))
            .AddSingleton<MainWindow>();
        if (options.IsDummy) services.AddDummyInfrastructure();
        else services.AddInfrastructure();

        var provider = services.BuildServiceProvider();
        _log = provider.GetRequiredService<IAppLog>();
        _log.Write(LogLevel.Information, "Start", $"VersionSidekick {typeof(App).Assembly.GetName().Version?.ToString(3)}, Windows {Environment.OSVersion.Version}, .NET {Environment.Version}");
        provider.GetRequiredService<ErrorHandler>().Attach(this);
        provider.GetRequiredService<MainWindow>().Show();
        _main = provider.GetRequiredService<MainViewModel>();
        await _main.StartAsync(options.Folder);
    }

    /// <summary>A question would hold up Windows, which is shutting down or signing out.</summary>
    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        if (MainWindow is { } window) WindowBehavior.SetClosingCommand(window, null);
        base.OnSessionEnding(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _main?.SaveLayout();
        _log?.Write(LogLevel.Information, "End", "VersionSidekick was closed.");
        _log?.Close();
        base.OnExit(e);
    }
}
