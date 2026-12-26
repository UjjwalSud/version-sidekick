using Microsoft.Extensions.DependencyInjection;
using MyGit.Infrastructure;
using MyGit.Infrastructure.Dummy;
using MyGit.Infrastructure.Dummy.Common;
using MyGit.Infrastructure.Settings;
using MyGit.Presentation;
using MyGit.Presentation.Common;

namespace MyGit.Tests.Common;

/// <summary>Builds the same service registrations as the app, without delays in the dummy provider.</summary>
public static class TestServices
{
    private static readonly Lazy<string> SettingsFolder = new(() =>
    {
        var folder = Directory.CreateTempSubdirectory("mygit-tests-").FullName;
        AppDomain.CurrentDomain.ProcessExit += (_, _) => Directory.Delete(folder, recursive: true);
        return folder;
    });

    public static ServiceProvider Create(bool dummy, bool simulateDelays = false, FakeDesktop? desktop = null, string? settingsFile = null)
    {
        desktop ??= new FakeDesktop();
        var services = new ServiceCollection().AddPresentation()
            .AddSingleton<IDialogService>(desktop).AddSingleton<IShellService>(desktop).AddSingleton<IThemeService>(desktop)
            .AddSingleton(new ProviderInfo("Test"));
        if (dummy) services.AddDummyInfrastructure().AddSingleton(new SampleStore(simulateDelays));
        else
        {
            // Never touch the real settings of the person running the tests.
            settingsFile ??= Path.Combine(SettingsFolder.Value, $"{Guid.NewGuid():N}.json");
            services.AddInfrastructure().AddSingleton<ISettingsStore>(_ => new SettingsStore(settingsFile));
        }
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
    }
}
