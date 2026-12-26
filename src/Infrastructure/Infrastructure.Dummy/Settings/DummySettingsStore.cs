namespace VersionSidekick.Infrastructure.Dummy.Settings;

/// <summary>Settings that last until the app closes.</summary>
public class DummySettingsStore : ISettingsStore
{
    public AppSettings Current { get; private set; } = new();

    public void Update(Func<AppSettings, AppSettings> change) => Current = change(Current);
}
