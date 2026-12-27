namespace VersionSidekick.Infrastructure.Dummy.Settings;

/// <summary>Settings that last until the app closes. Starts with the sample repository list.</summary>
public class DummySettingsStore : ISettingsStore
{
    public AppSettings Current { get; private set; } = new() { Repositories = SampleRepositories.Registered };

    public string? LoadProblem => null;

    public bool Update(Func<AppSettings, AppSettings> change)
    {
        Current = change(Current);
        return true;
    }
}
