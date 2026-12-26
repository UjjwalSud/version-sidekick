namespace VersionSidekick.Application.Settings;

/// <summary>Keeps the user's VersionSidekick settings.</summary>
public interface ISettingsStore
{
    AppSettings Current { get; }

    void Update(Func<AppSettings, AppSettings> change);
}
