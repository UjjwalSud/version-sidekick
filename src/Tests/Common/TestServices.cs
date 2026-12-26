using Microsoft.Extensions.DependencyInjection;
using MyGit.Infrastructure;
using MyGit.Infrastructure.Dummy;
using MyGit.Infrastructure.Dummy.Common;
using MyGit.Presentation;
using MyGit.Presentation.Common;

namespace MyGit.Tests.Common;

/// <summary>Builds the same service registrations as the app, without delays in the dummy provider.</summary>
public static class TestServices
{
    public static ServiceProvider Create(bool dummy, bool simulateDelays = false, FakeDesktop? desktop = null)
    {
        desktop ??= new FakeDesktop();
        var services = new ServiceCollection().AddPresentation()
            .AddSingleton<IDialogService>(desktop).AddSingleton<IShellService>(desktop).AddSingleton<IThemeService>(desktop)
            .AddSingleton(new ProviderInfo("Test"));
        if (dummy) services.AddDummyInfrastructure().AddSingleton(new SampleStore(simulateDelays));
        else services.AddInfrastructure();
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
    }
}
