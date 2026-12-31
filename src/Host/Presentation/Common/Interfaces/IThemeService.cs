namespace VersionSidekick.Presentation.Common.Interfaces;

/// <summary>Switches the colours of the whole app. Implemented by the desktop app.</summary>
public interface IThemeService
{
    void Apply(Theme theme);
}
