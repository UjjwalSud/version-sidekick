namespace VersionSidekick.Application.Settings;

/// <summary>Keeps the user's VersionSidekick settings.</summary>
public interface ISettingsStore
{
    /// <summary>As of the last change. Other windows can have saved since.</summary>
    AppSettings Current { get; }

    /// <summary>What the user must be told about loading the settings, or null if all went well.</summary>
    string? LoadProblem { get; }

    /// <summary>
    /// Applies a change to the latest saved settings and saves them. Make the change from the given settings, not from <see cref="Current"/>.
    /// Returns false if it could not be saved; it stays in use, and is saved with the next change.
    /// </summary>
    bool Update(Func<AppSettings, AppSettings> change);
}
