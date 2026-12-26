namespace MyGit.Application.Settings;

/// <summary>Keeps the user's MyGit settings.</summary>
public interface ISettingsStore
{
    AppSettings Current { get; }

    void Update(Func<AppSettings, AppSettings> change);
}
