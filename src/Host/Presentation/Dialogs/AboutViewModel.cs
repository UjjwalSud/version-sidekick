namespace VersionSidekick.Presentation.Dialogs;

/// <summary>The About window.</summary>
public class AboutViewModel
{
    public string Name => "VersionSidekick";

    public string Tagline => "Your everyday version control companion.";

    public string Version { get; } = $"Version {typeof(AboutViewModel).Assembly.GetName().Version?.ToString(3)}";

    public string Description => "A Windows desktop app for everyday work with Git®.";

    /// <summary>Asked for by the Git trademark policy. See Wiki/Design/Branding/Branding.md.</summary>
    public string Notice =>
        "VersionSidekick is an independent project and is not affiliated with or endorsed by the Git Project. Git and the Git logo are either "
        + "registered trademarks or trademarks of Software Freedom Conservancy, Inc., corporate home of the Git Project, in the United States "
        + "and/or other countries.";
}
