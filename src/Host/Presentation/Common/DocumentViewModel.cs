namespace VersionSidekick.Presentation.Common;

/// <summary>A document tab in the centre of the window.</summary>
public abstract class DocumentViewModel(RepositorySession session, string title, string icon, bool canClose = false) : ScreenViewModel(session)
{
    public string Title { get; } = title;

    public string Icon { get; } = icon;

    public bool CanClose { get; } = canClose;
}
