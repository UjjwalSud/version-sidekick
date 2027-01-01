using System.Threading.Tasks;
using System.Windows;
using VersionSidekick.Application.Logs;
using VersionSidekick.Domain.Enums.Logs;
using VersionSidekick.Presentation.Common;

namespace VersionSidekick.App.Services;

/// <summary>Handles the errors that nothing else has handled: it records them, tells the user, and keeps the app open.</summary>
public class ErrorHandler(IAppLog log, RepositorySession session)
{
    private const string Operation = "Unexpected error";

    public void Attach(System.Windows.Application app)
    {
        app.DispatcherUnhandledException += (_, e) =>
        {
            session.ShowError(Operation, e.Exception);
            // Without a window, the app would keep running unseen.
            e.Handled = app.MainWindow is { IsVisible: true };
        };
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            e.SetObserved();
            app.Dispatcher.BeginInvoke(() => session.ShowError(Operation, e.Exception));
        };
        // The app is about to end, and this cannot stop it.
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception error) log.Write(LogLevel.Error, Operation, error);
            log.Close();
        };
    }
}
