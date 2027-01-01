using Microsoft.Extensions.DependencyInjection;
using VersionSidekick.Infrastructure;
using VersionSidekick.Infrastructure.Dummy;
using VersionSidekick.Infrastructure.Dummy.Common;
using VersionSidekick.Infrastructure.Dummy.Logs;
using VersionSidekick.Infrastructure.Settings;
using VersionSidekick.Presentation;
using VersionSidekick.Presentation.Common;

namespace VersionSidekick.Tests.Common;

/// <summary>Builds the same service registrations as the app, without delays in the dummy provider.</summary>
public static class TestServices
{
    private static readonly Lazy<string> SettingsFolder = new(() =>
    {
        var folder = Directory.CreateTempSubdirectory("version-sidekick-tests-").FullName;
        AppDomain.CurrentDomain.ProcessExit += (_, _) => Directory.Delete(folder, recursive: true);
        return folder;
    });

    public static ServiceProvider Create(bool dummy, bool simulateDelays = false, FakeDesktop? desktop = null, string? settingsFile = null)
    {
        desktop ??= new FakeDesktop();
        var services = new ServiceCollection().AddPresentation()
            .AddSingleton<IDialogService>(desktop).AddSingleton<IShellService>(desktop).AddSingleton<IThemeService>(desktop).AddSingleton<IExplorerMenu>(desktop)
            .AddSingleton(new ProviderInfo("Test"));
        if (dummy) services.AddDummyInfrastructure().AddSingleton(new SampleStore(simulateDelays));
        else
        {
            // Never touch the real settings and log of the person running the tests.
            settingsFile ??= Path.Combine(SettingsFolder.Value, $"{Guid.NewGuid():N}.json");
            services.AddInfrastructure().AddSingleton<IAppLog, DummyAppLog>()
                .AddSingleton<ISettingsStore>(p => new SettingsStore(settingsFile, p.GetRequiredService<IAppLog>()));
        }
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
    }
}
