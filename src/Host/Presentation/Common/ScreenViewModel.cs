namespace VersionSidekick.Presentation.Common;

/// <summary>Base for every screen: gives access to the session and keeps command states current.</summary>
public abstract class ScreenViewModel : ObservableObject
{
    protected ScreenViewModel(RepositorySession session)
    {
        Session = session;
        session.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(RepositorySession.Message) or nameof(RepositorySession.Notification)) return;
            foreach (var command in Commands) command.NotifyCanExecuteChanged();
        };
    }

    public RepositorySession Session { get; }

    /// <summary>Commands whose availability depends on the session.</summary>
    protected virtual IEnumerable<IRelayCommand> Commands => [];

    protected bool IsReady => Session.IsReady;

    protected string Repository => Session.Repository ?? throw new InvalidOperationException("No repository is open.");

    /// <summary>Loads the screen for the open repository.</summary>
    public abstract Task LoadAsync(RepositoryStatus status);
}
