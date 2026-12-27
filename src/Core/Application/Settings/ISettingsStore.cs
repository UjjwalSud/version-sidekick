namespace VersionSidekick.Application.Settings;

/// <summary>Keeps the user's VersionSidekick settings.</summary>
public interface ISettingsStore
{
    AppSettings Current { get; }

    /// <summary>Applies a change and saves it. Returns false if it could not be saved; it then lasts until the app closes.</summary>
    bool Update(Func<AppSettings, AppSettings> change);
}
