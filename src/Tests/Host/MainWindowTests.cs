using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using VersionSidekick.App.Controls;
using VersionSidekick.App.Services;
using VersionSidekick.App.Views.Dialogs;
using VersionSidekick.App.Views.Shell;
using VersionSidekick.Infrastructure.Dummy.SampleData;
using VersionSidekick.Presentation.Common;
using VersionSidekick.Presentation.Dialogs;
using VersionSidekick.Presentation.Shell;

namespace VersionSidekick.Tests.Host;

/// <summary>Opens the real window, off screen, on sample data.</summary>
public class MainWindowTests
{
    [Fact]
    public void Every_document_renders_in_both_themes_without_binding_errors()
    {
        var errors = new ErrorListener();
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                Render(errors);
            }
            catch (Exception ex)
            {
                failure = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(60)), "The window did not finish in time.");
        Assert.Null(failure);
        Assert.Empty(errors.Messages);
    }

    private static void Render(ErrorListener errors)
    {
        PresentationTraceSources.Refresh();
        PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Warning;
        PresentationTraceSources.DataBindingSource.Listeners.Add(errors);

        var application = new System.Windows.Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        foreach (var name in new[] { "Colors.Light", "Icons", "Controls", "Lists", "Menus" })
            application.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri($"/VersionSidekick.App;component/Styles/{name}.xaml", UriKind.Relative) });

        var desktop = new FakeDesktop { Folder = SampleRepositories.Folder };
        using var services = TestServices.Create(dummy: true, desktop: desktop);
        var main = services.GetRequiredService<MainViewModel>();
        var window = new MainWindow(main) { WindowStartupLocation = WindowStartupLocation.Manual, Left = -20000, ShowActivated = false, ShowInTaskbar = false };
        window.Show();
        foreach (var repository in new[] { "shop-api", "merge-conflict", "brand-new", "large-history" })
        {
            Wait(main.Repositories.OpenAsync(SampleRepositories.Folder + repository));
            foreach (var kind in Enum.GetValues<DocumentKind>())
            {
                main.ShowCommand.Execute(kind);
                Pump(TimeSpan.FromMilliseconds(30));
            }
        }

        CheckDiffSidesScrollTogether(window, main);
        CheckCopy(window, main, desktop);
        CheckRepositories(main);

        // The largest sample has 1500 changed files. Only the visible ones may be created.
        Wait(main.Repositories.OpenAsync(SampleRepositories.Folder + "large-history"));
        main.ShowCommand.Execute(DocumentKind.Incoming);
        foreach (var isTree in new[] { false, true })
        {
            main.Changes.IsTree = isTree;
            Pump(TimeSpan.FromMilliseconds(100));
            Assert.True(main.Changes.Rows.Count > 1500);
            Assert.InRange(Count<ListBoxItem>(window), 1, 200);
        }
        main.Changes.SelectedRow = main.Changes.Rows[^1];
        Pump(TimeSpan.FromMilliseconds(100));

        Assert.Contains(((BitmapFrame)window.Icon).Decoder.Frames, f => f.PixelWidth == 256);
        var about = new AboutWindow { DataContext = new AboutViewModel(), WindowStartupLocation = WindowStartupLocation.Manual, Left = -20000, ShowActivated = false };
        about.Show();
        Pump(TimeSpan.FromMilliseconds(100));
        Assert.InRange(about.ActualHeight, 200, 400);
        about.Close();

        new ThemeService().Apply(dark: true);
        Pump(TimeSpan.FromMilliseconds(100));
        Assert.Equal(Color.FromRgb(0x25, 0x2A, 0x30), ((SolidColorBrush)window.Background).Color);
        Assert.Same(window.FindResource("Text"), Find<CodeLine>(window, c => c.Line!.IsCode)!.GetValue(CodeLine.ForegroundProperty));
        window.Close();
        application.Shutdown();
    }

    private static void CheckCopy(Window window, MainViewModel main, FakeDesktop desktop)
    {
        Wait(main.Repositories.OpenAsync(SampleRepositories.DefaultPath));
        main.ShowCommand.Execute(DocumentKind.Incoming);
        Pump(TimeSpan.FromMilliseconds(300));
        var left = Find<CodeList>(window, c => c.Name == "Left")!;
        var right = Find<CodeList>(window, c => c.Name == "Right")!;
        Assert.False(ApplicationCommands.Copy.CanExecute(null, right));

        // Selected from the bottom up, but copied from the top down.
        var lines = main.Sync.Review.Diff.Content.Right;
        right.SelectedItems.Add(lines[3]);
        right.SelectedItems.Add(lines[1]);
        ApplicationCommands.Copy.Execute(null, right);
        Assert.Equal(lines[1].Source + Environment.NewLine + lines[3].Source, desktop.Copied);

        left.SelectAll();
        Assert.Empty(right.SelectedItems);
        ApplicationCommands.Copy.Execute(null, left);
        Assert.Equal(main.Sync.Review.Diff.Content.Left.Count(l => l.IsCode), desktop.Copied!.Split(Environment.NewLine).Length);
    }

    private static void CheckRepositories(MainViewModel main)
    {
        main.ShowCommand.Execute(DocumentKind.Repositories);
        Wait(main.Repositories.FetchAllCommand.ExecuteAsync(null));
        Wait(main.Repositories.Finder.FindCommand.ExecuteAsync(null));
        Assert.True(main.Repositories.Finder.IsOpen);
        Pump(TimeSpan.FromMilliseconds(100));
        main.Repositories.Finder.CloseCommand.Execute(null);
        main.OpenRepositoryPickerCommand.Execute(null);
        Pump(TimeSpan.FromMilliseconds(100));
        main.Repositories.Picker.NextCommand.Execute(null);
        main.ClosePickersCommand.Execute(null);
        Pump(TimeSpan.FromMilliseconds(100));
    }

    private static void CheckDiffSidesScrollTogether(Window window, MainViewModel main)
    {
        Wait(main.Repositories.OpenAsync(SampleRepositories.DefaultPath));
        main.ShowCommand.Execute(DocumentKind.Incoming);
        Pump(TimeSpan.FromMilliseconds(300));
        var (left, right) = (Side("Left"), Side("Right"));
        right.ScrollToEnd();
        Pump(TimeSpan.FromMilliseconds(100));
        Assert.True(right.VerticalOffset > 0);
        Assert.Equal(right.VerticalOffset, left.VerticalOffset);
        left.ScrollToHome();
        Pump(TimeSpan.FromMilliseconds(100));
        Assert.Equal(0, right.VerticalOffset);

        // Only the right side is wide enough to scroll here, so the left side must not pull it back.
        main.ShowCommand.Execute(DocumentKind.Working);
        Pump(TimeSpan.FromMilliseconds(300));
        right = Side("Right");
        right.ScrollToRightEnd();
        Pump(TimeSpan.FromMilliseconds(100));
        Assert.True(right.ScrollableWidth > 0);
        Assert.Equal(right.ScrollableWidth, right.HorizontalOffset, 1.0);

        ScrollViewer Side(string name) => Find<ScrollViewer>(Find<ItemsControl>(window, c => c.Name == name)!)!;
    }

    private static T? Find<T>(DependencyObject parent, Func<T, bool>? match = null) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T found && match?.Invoke(found) != false) return found;
            if (Find(child, match) is { } nested) return nested;
        }
        return null;
    }

    private static int Count<T>(DependencyObject parent) => Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(parent))
        .Select(i => VisualTreeHelper.GetChild(parent, i)).Sum(c => (c is T ? 1 : 0) + Count<T>(c));

    private static void Wait(Task task)
    {
        while (!task.IsCompleted) Pump(TimeSpan.FromMilliseconds(10));
        task.GetAwaiter().GetResult();
    }

    private static void Pump(TimeSpan time)
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer(time, DispatcherPriority.ApplicationIdle, (_, _) => frame.Continue = false, Dispatcher.CurrentDispatcher);
        Dispatcher.PushFrame(frame);
        timer.Stop();
    }

    private sealed class ErrorListener : TraceListener
    {
        public List<string> Messages { get; } = [];

        public override void Write(string? message)
        {
        }

        public override void WriteLine(string? message) => Messages.Add(message ?? "");
    }
}
