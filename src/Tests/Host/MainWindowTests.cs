using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using VersionSidekick.App.Behaviors;
using VersionSidekick.App.Controls;
using VersionSidekick.App.Converters;
using VersionSidekick.App.Services;
using VersionSidekick.App.Views.Branches;
using VersionSidekick.App.Views.Diffs;
using VersionSidekick.App.Views.Dialogs;
using VersionSidekick.App.Views.Shell;
using VersionSidekick.App.Views.Worktrees;
using VersionSidekick.Presentation.Diffs;
using VersionSidekick.Presentation.Output;
using VersionSidekick.Infrastructure.Dummy.Logs;
using VersionSidekick.Infrastructure.Dummy.SampleData;
using VersionSidekick.Presentation.Common;
using VersionSidekick.Presentation.Dialogs;
using VersionSidekick.Presentation.Explorer;
using VersionSidekick.Presentation.Logs;
using VersionSidekick.Presentation.Shell;

namespace VersionSidekick.Tests.Host;

/// <summary>Opens the real window, off screen, on sample data.</summary>
public class MainWindowTests
{
    [Fact]
    public void Every_document_renders_in_every_theme_without_binding_errors()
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
        foreach (var name in new[] { "Colors.Default", "Icons", "Controls", "Lists", "Menus" })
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
        CheckImages(window, main, desktop);
        CheckLargeImage(window, main);
        CheckOutput(window, main);
        CheckDeletedFiles(window, main);
        CheckRepositories(main);
        CheckReordering(window, main);
        CheckLogs(window, main, services.GetRequiredService<IAppLog>());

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
        CheckWorktree(window, main, desktop);

        CheckThemes(window, main);
        CheckClosing(window, main, desktop);
        CheckUnexpectedErrors(application, window, services);
        application.Shutdown();
    }

    private static void CheckClosing(Window window, MainViewModel main, FakeDesktop desktop)
    {
        var end = new TaskCompletionSource();
        var operation = main.Session.RunAsync("git push", "Push completed", _ => end.Task);
        desktop.Accept = false;
        window.Close();
        Assert.True(window.IsVisible);
        Assert.Equal("Close VersionSidekick", desktop.Asked[^1]);
        desktop.Accept = true;
        end.SetResult();
        Wait(operation);
    }

    /// <summary>Closes the window, because an error without a window must end the app.</summary>
    private static void CheckUnexpectedErrors(System.Windows.Application application, Window window, IServiceProvider services)
    {
        var log = (DummyAppLog)services.GetRequiredService<IAppLog>();
        var session = services.GetRequiredService<RepositorySession>();
        new ErrorHandler(log, session).Attach(application);
        var before = log.Entries.Count;
        Fail("Seen");
        Assert.Equal("Something went wrong. The details are in the application log.", session.Notification);
        Assert.Equal((before + 1, "Seen"), (log.Entries.Count, log.Entries.Last().Message));
        window.Close();
        Assert.Throws<InvalidOperationException>(() => Fail("Without a window"));
        Assert.Equal("Without a window", log.Entries.Last().Message);

        void Fail(string message)
        {
            application.Dispatcher.BeginInvoke(() => throw new InvalidOperationException(message));
            Pump(TimeSpan.FromMilliseconds(50));
        }
    }

    private static void CheckLogs(Window window, MainViewModel main, IAppLog log)
    {
        for (var i = 0; i < 450; i++) log.Write(LogLevel.Information, "Test", $"Entry {i}");
        log.Write(LogLevel.Error, "Newest", new InvalidOperationException("Failed"));
        main.ShowCommand.Execute(DocumentKind.Logs);
        Pump(TimeSpan.FromMilliseconds(200));
        var list = Find<ListBox>(window, l => l.IsVisible && System.Windows.Automation.AutomationProperties.GetName(l) == "Log entries")!;
        Assert.Equal(LogsViewModel.Step, list.Items.Count);
        Assert.InRange(Count<ListBoxItem>(list), 1, 60);
        Assert.Same(window.FindResource("Bad"), Find<TextBlock>(list, t => t.Text == "Error")!.Foreground);
        Assert.Same(window.FindResource("Text"), Find<TextBlock>(list, t => t.Text == "Information")!.Foreground);
        Assert.Equal("Today", ((LogPeriodViewModel)Find<ComboBox>(window, c => c.IsVisible && System.Windows.Automation.AutomationProperties.GetName(c) == "Period")!.SelectedItem).Title);

        list.SelectedIndex = 0;
        Pump(TimeSpan.FromMilliseconds(100));
        Assert.Contains("System.InvalidOperationException", Find<TextBox>(window, t => t.IsVisible && t.IsReadOnly)!.Text);

        // The place in the list is kept when older entries are added.
        var scroll = Find<ScrollViewer>(list)!;
        scroll.ScrollToEnd();
        Pump(TimeSpan.FromMilliseconds(100));
        var place = scroll.VerticalOffset;
        Find<Button>(window, b => b.IsVisible && b.Content is "Show older")!.Command.Execute(null);
        Pump(TimeSpan.FromMilliseconds(100));
        Assert.Equal(2 * LogsViewModel.Step, list.Items.Count);
        Assert.True(place > 0);
        Assert.Equal(place, scroll.VerticalOffset, 1.0);

        Find<RadioButton>(window, r => r.IsVisible && r.Content is "Errors")!.IsChecked = true;
        Pump(TimeSpan.FromMilliseconds(100));
        Assert.All(main.Logs.Entries, e => Assert.Equal("Error", e.Severity));
        Assert.Equal("Newest", main.Logs.Selected!.Operation);
        Assert.Null(Find<Button>(window, b => b.IsVisible && b.Content is "Show older"));
        main.CloseCommand.Execute(main.Logs);
        Assert.Empty(main.Logs.Entries);
    }

    private static void CheckDeletedFiles(Window window, MainViewModel main)
    {
        TextBlock Row(string name) => Find<TextBlock>(window, t => t.IsVisible && t.Inlines.FirstInline is Run r && r.Text == name)!;
        TextDecorationCollection Line(string name) => Row(name).Inlines.FirstInline.TextDecorations;

        Wait(main.Repositories.OpenAsync(SampleRepositories.Folder + "notes"));
        foreach (var isTree in new[] { false, true })
        {
            main.Changes.IsTree = isTree;
            Pump(TimeSpan.FromMilliseconds(100));
            Assert.Equal(TextDecorations.Strikethrough, Line("old-ideas.md"));
            Assert.Empty(Line("ideas.md"));
            Assert.Empty(Row("old-ideas.md").Inlines.LastInline.TextDecorations); // The folder
        }

        main.ShowCommand.Execute(DocumentKind.History);
        var review = main.History.Review;
        review.SelectedCommit = review.Commits.First(c => c.Subject == "Return orders by id");
        Pump(TimeSpan.FromMilliseconds(100));
        Assert.Equal(TextDecorations.Strikethrough, Line("OrderCache.cs"));
        Assert.Empty(Line("OrderService.cs"));
    }

    private static void CheckThemes(Window window, MainViewModel main)
    {
        // The fake desktop records the choice, so the colours are changed here.
        main.ShowCommand.Execute(DocumentKind.Settings);
        Pump(TimeSpan.FromMilliseconds(100));
        Find<RadioButton>(window, r => r.Content is "Blue")!.IsChecked = true;
        Assert.Equal(Theme.Blue, main.Settings.Theme);
        main.ShowCommand.Execute(DocumentKind.Incoming);
        foreach (var (theme, frame) in new[] { (Theme.Blue, Color.FromRgb(0x29, 0x39, 0x55)), (Theme.Dark, Color.FromRgb(0x25, 0x2A, 0x30)) })
        {
            new ThemeService().Apply(theme);
            Pump(TimeSpan.FromMilliseconds(100));
            Assert.Equal(frame, ((SolidColorBrush)window.Background).Color);
            Assert.Same(window.FindResource("Text"), Find<CodeLine>(window, c => c.Line!.IsCode)!.GetValue(CodeLine.ForegroundProperty));
            Assert.Same(window.FindResource("File.Green"), Find<FileIcon>(window, i => i.IsVisible && i.Type?.Letters == "C#")!.Foreground);
        }

        // The sun button has the same choices.
        var button = Find<MenuItem>(window, m => m.ToolTip is "Theme")!;
        button.IsSubmenuOpen = true;
        Pump(TimeSpan.FromMilliseconds(100));
        var choices = main.Settings.Themes.Select(t => (MenuItem)button.ItemContainerGenerator.ContainerFromItem(t)).ToList();
        Assert.Equal([("Default", false), ("Blue", true), ("Dark", false)], choices.Select(c => ((string)c.Header, c.IsChecked)));
        choices[0].Command.Execute(null);
        Assert.Equal((Theme.Default, true), (main.Settings.Theme, choices[0].IsChecked));
        button.IsSubmenuOpen = false;
    }

    private static void CheckWorktree(Window window, MainViewModel main, FakeDesktop desktop)
    {
        Wait(main.Repositories.OpenAsync(SampleRepositories.DefaultPath));
        Assert.False(Find<WorktreeBar>(window)!.IsVisible);
        (desktop.CanOpenWindows, desktop.Accept) = (false, false);
        desktop.FillIn = branch =>
        {
            var dialog = new NewBranchWindow { DataContext = branch, WindowStartupLocation = WindowStartupLocation.Manual, Left = -20000, ShowActivated = false };
            dialog.Show();
            Pump(TimeSpan.FromMilliseconds(100));
            Assert.InRange(dialog.ActualHeight, 200, 320);
            Find<TextBox>(dialog)!.Text = "topic";
            var bases = Find<ComboBox>(dialog)!;
            bases.IsDropDownOpen = true;
            Pump(TimeSpan.FromMilliseconds(100));
            Assert.True(bases.ItemContainerGenerator.ContainerFromIndex(1) is ComboBoxItem { IsVisible: true });
            bases.SelectedIndex = 1;
            bases.IsDropDownOpen = false;
            Find<CheckBox>(dialog, c => c.Content is string text && text.StartsWith("Separate"))!.IsChecked = true;
            Pump(TimeSpan.FromMilliseconds(100));
            Assert.Equal((@"C:\Samples\shop-api-topic", true), (Find<TextBox>(dialog, t => t.Text.Contains('\\'))!.Text, branch.CanAccept));
            Assert.Equal(branch.Bases[1], branch.Base);
            Assert.False(Find<CheckBox>(dialog, c => c.Content is "Checkout branch")!.IsEnabled);
            dialog.Close();
            desktop.Accept = true;
        };
        Wait(main.Branches.CreateCommand.ExecuteAsync(null));
        Pump(TimeSpan.FromMilliseconds(100));
        Assert.True(Find<WorktreeBar>(window)!.IsVisible);
        Wait(main.Worktrees.RemoveCommand.ExecuteAsync(null));
        Pump(TimeSpan.FromMilliseconds(100));
        Assert.False(Find<WorktreeBar>(window)!.IsVisible);
    }

    private static void CheckCopy(Window window, MainViewModel main, FakeDesktop desktop)
    {
        Wait(main.Repositories.OpenAsync(SampleRepositories.DefaultPath));
        main.ShowCommand.Execute(DocumentKind.Incoming);
        Pump(TimeSpan.FromMilliseconds(300));
        var left = Find<CodeList>(window, c => c.Name == "Left")!;
        var right = Find<CodeList>(window, c => c.Name == "Right")!;
        Assert.False(ApplicationCommands.Copy.CanExecute(null, right));

        // Dragged from the middle of a line to the middle of a later one, and back up again.
        var lines = main.Sync.Review.Diff.Content.Right;
        right.Press(Place(right, 3, 7));
        Assert.False(ApplicationCommands.Copy.CanExecute(null, right));
        right.DragTo(Place(right, 5, 9));
        Assert.Equal((new CodePosition(3, 7), new CodePosition(5, 9)), (right.Selection!.Anchor, right.Selection.Caret));
        ApplicationCommands.Copy.Execute(null, right);
        Assert.Equal(string.Join(Environment.NewLine, lines[3].Source[7..], lines[4].Source, lines[5].Source[..9]), desktop.Copied);
        right.DragTo(Place(right, 3, 7));
        Assert.True(right.Selection.IsEmpty);

        // Double click, Shift+click, a line number, and the keys.
        right.Press(Place(right, 3, 9), clicks: 2);
        right.DragTo(Place(right, 3, 9));
        Assert.Equal("sealed", right.Selection.GetText());
        right.Press(Place(right, 3, 2), extend: true);
        Assert.Equal("blic ", right.Selection.GetText());
        right.Press(new Point(10, (3 * 22) + 5));
        Assert.Equal(lines[3].Source, right.Selection.GetText());
        right.Press(Place(right, 3, 0));
        right.ExtendBy(Key.Right);
        Assert.Equal("p", right.Selection.GetText());
        right.ExtendBy(Key.End);
        right.ExtendBy(Key.Down);
        right.ExtendBy(Key.Home);
        Assert.Equal(lines[3].Source + Environment.NewLine, right.Selection.GetText());

        // Only one side has a selection.
        ApplicationCommands.SelectAll.Execute(null, left);
        Assert.Null(right.Selection);
        ApplicationCommands.Copy.Execute(null, left);
        Assert.Equal(main.Sync.Review.Diff.Content.Left.Count(l => l.IsCode), desktop.Copied!.Split(Environment.NewLine).Length);

        // Below the list it scrolls, and rows that are used again show their own part of the selection.
        left.Press(Place(left, 2, 0));
        for (var i = 0; i < 20; i++)
        {
            left.DragTo(new Point(100, left.ActualHeight + 60));
            Pump(TimeSpan.FromMilliseconds(20));
        }
        Assert.True(Find<ScrollViewer>(left)!.VerticalOffset > 0);
        Assert.Equal(left.Items.Count - 1, left.Selection!.Caret.Line);

        // A new comparison starts without a selection.
        main.Sync.Review.SelectedFile = main.Sync.Review.Files[1];
        Pump(TimeSpan.FromMilliseconds(500));
        Assert.Null(left.Selection);
        CheckWideCharacters();
    }

    private static void CheckImages(Window window, MainViewModel main, FakeDesktop desktop)
    {
        Wait(main.Repositories.OpenAsync(SampleRepositories.DefaultPath));
        main.ShowCommand.Execute(DocumentKind.History);
        var review = main.History.Review;
        review.SelectedCommit = review.Commits.First(c => c.Subject == "Add order service");
        Pump(TimeSpan.FromMilliseconds(300));
        review.SelectedFile = review.Files.Single(f => f.Path == "assets/logo.png");
        Pump(TimeSpan.FromMilliseconds(300));
        Assert.All(new[] { "Before · Parent commit", $"After · {review.SelectedCommit.ShortHash}" }, title =>
        {
            var image = Find<Image>(window, i => i.IsVisible && System.Windows.Automation.AutomationProperties.GetName(i) == title)!;
            Assert.Equal(160, ((BitmapSource)image.Source).PixelWidth);
            Assert.InRange(image.ActualWidth, 50, 160);
        });
        Assert.Null(Find<CodeList>(window, c => c.IsVisible));
        // The path of the file can be copied from the line above it.
        var copy = Find<Button>(window, b => b.IsVisible && b.ToolTip is "Copy path")!;
        copy.Command.Execute(null);
        Assert.Equal(SampleRepositories.DefaultPath + @"\assets\logo.png", desktop.Copied);
        Assert.NotNull(Find<Button>(window, b => b.IsVisible && b.ToolTip is "Open in Windows Explorer")!.Command);
        // The two sides share the whole width.
        var sides = new[] { review.Diff.BeforeImage, review.Diff.AfterImage }.Select(i => Find<ContentControl>(window, c => c.IsVisible && ReferenceEquals(c.Content, i))!.ActualWidth).ToList();
        Assert.Equal(sides[0], sides[1], tolerance: 1);
        Assert.InRange(sides.Sum(), Find<DiffView>(window, d => d.IsVisible)!.ActualWidth - 5, double.MaxValue);

        var converter = new PictureConverter();
        foreach (var data in new byte[]?[] { null, [], [1, 2, 3], SampleImages.NewLogo[..60] })
            Assert.Null(converter.Convert(data, typeof(ImageSource), null, System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>Characters that are wider than others are still found where they are drawn.</summary>
    private static void CheckLargeImage(Window window, MainViewModel main)
    {
        Wait(main.History.Review.Diff.ShowFileAsync(new FileChange("large.png", ChangeKind.Added), "Parent commit", "abc", _ => Task.FromResult(""),
            _ => Task.FromResult(new ImageVersions(null, ImageVersions.TooLarge))));
        Pump(TimeSpan.FromMilliseconds(100));
        Assert.NotNull(Find<TextBlock>(window, t => t.IsVisible && t.Text == "This image is too large to show."));
        Assert.NotNull(Find<TextBlock>(window, t => t.IsVisible && t.Text == "More than 50 MB"));
    }

    private static void CheckWideCharacters()
    {
        var line = new CodeLine { Line = new DiffLineViewModel(1, "\tx = \"日本😀語\";", DiffLineKind.Context, []) };
        foreach (var column in new[] { 0, 4, 5, 9, 10, 11, 13, 14, 16 }) Assert.Equal(column, line.GetColumn(line.GetX(column) + 0.5));
        Assert.True(line.GetX(10) - line.GetX(9) > (line.GetX(5) - line.GetX(4)) * 1.3);

        // Only the start of a very long line can be shown, in one row. Selecting past it takes the rest.
        var code = string.Concat(Enumerable.Repeat("x = 1; ", 10_000));
        var longLine = new CodeLine { Line = new DiffLineViewModel(1, code, DiffLineKind.Context, []) };
        Assert.Equal(5_000, longLine.GetColumn(longLine.GetX(5_000) + 0.5));
        Assert.Equal(code.Length, longLine.GetColumn(1_000_000));
        longLine.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Assert.InRange(longLine.DesiredSize.Height, 1, 22);
    }

    /// <summary>The place of a character in the list.</summary>
    private static Point Place(CodeList list, int line, int column)
    {
        var code = Find<CodeLine>(list, c => ReferenceEquals(c.Line, list.Items[line]))!;
        return code.TranslatePoint(new Point(code.GetX(column) + 1, 5), list);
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

    private static void CheckReordering(Window window, MainViewModel main)
    {
        Wait(main.Repositories.OpenAsync(SampleRepositories.Folder + "clean"));
        Pump(TimeSpan.FromMilliseconds(100));
        var tree = Find<TreeView>(window)!;
        var reorder = ReorderBehavior.Of(tree)!;
        Assert.Equal(["Contoso: shop-api clean failing-remote", "Fabrikam: merge-conflict large-history moved-away", "brand-new", "notes"], Titles());

        // Into a folder: in front of its first repository, whose upper half is under the mouse, and on its name.
        Drag("notes", Top("shop-api") + 2);
        Assert.Equal("Contoso: notes shop-api clean failing-remote", Titles()[0]);
        Drag("notes", Top("Fabrikam") + 2);
        Assert.Equal("Fabrikam: merge-conflict large-history moved-away notes", Titles()[1]);

        // The open repository counts with everything below it.
        Drag("notes", Top("clean") + Row("clean").ActualHeight - 2);
        Assert.Equal("Contoso: shop-api clean notes failing-remote", Titles()[0]);

        // Out of the folder again, to the end.
        Find<ScrollViewer>(tree)!.ScrollToEnd();
        Pump(TimeSpan.FromMilliseconds(30));
        Drag("notes", Math.Min(Top("brand-new") + Row("brand-new").ActualHeight + 20, tree.ActualHeight - 1));
        Assert.Equal(["brand-new", "notes"], Titles()[2..]);

        // A folder stays above the repositories that are in none.
        Find<ScrollViewer>(tree)!.ScrollToHome();
        Pump(TimeSpan.FromMilliseconds(30));
        Drag("Fabrikam", Top("Contoso") + 2);
        Assert.Equal(["Fabrikam", "Contoso", "brand-new", "notes"], main.Explorer.Nodes.Select(n => n.Title));
        Drag("Fabrikam", Top("notes") + 2);
        Assert.Equal(["Contoso", "Fabrikam", "brand-new", "notes"], main.Explorer.Nodes.Select(n => n.Title));

        // Outside the tree, cancelled, and rows that cannot be dragged: a branch, and the arrow of a repository.
        var titles = Titles();
        Drag("notes", -20);
        Assert.Equal(titles, Titles());
        reorder.Press(Row("notes"), new Point());
        reorder.DragTo(new Point(20, 0));
        Assert.True(Preview()!.HasTarget);
        Assert.Same(Cursors.Arrow, tree.Cursor);
        reorder.DragTo(new Point(tree.ActualWidth + 20, 20));
        Assert.False(Preview()!.HasTarget);
        Assert.Same(Cursors.No, tree.Cursor);
        reorder.DragTo(new Point(20, 0));
        reorder.Cancel();
        reorder.Drop();
        Assert.Null(Preview());
        Assert.Null(tree.Cursor);
        foreach (var source in new DependencyObject[] { Find<TreeViewItem>(Row("clean"))!, Find<ToggleButton>(Row("clean"))! })
        {
            reorder.Press(source, new Point());
            reorder.DragTo(new Point(20, 0));
            Assert.False(reorder.IsDragging);
        }
        Assert.Equal(titles, Titles());

        void Drag(string name, double place)
        {
            reorder.Press(Find<TextBlock>(Row(name), t => t.Text == name), new Point());
            reorder.DragTo(new Point(20, place));
            Pump(TimeSpan.FromMilliseconds(30));
            reorder.Drop();
            Pump(TimeSpan.FromMilliseconds(30));
        }

        List<string> Titles() => [.. main.Explorer.Nodes.Select(n => n.Folder is null ? n.Title : $"{n.Title}: {string.Join(' ', n.Children.Select(c => c.Title))}")];
        TreeViewItem Row(string name) => FindRow(tree, main.Explorer.Nodes, name)
            ?? main.Explorer.Nodes.Where(n => n.Folder is not null).Select(n => FindRow(FindRow(tree, main.Explorer.Nodes, n.Title)!, n.Children, name)).First(r => r is not null)!;
        TreeViewItem? FindRow(ItemsControl parent, IEnumerable<TreeNodeViewModel> nodes, string name) =>
            nodes.SingleOrDefault(n => n.Title == name) is { } node ? (TreeViewItem?)parent.ItemContainerGenerator.ContainerFromItem(node) : null;
        double Top(string name) => Row(name).TranslatePoint(new Point(), tree).Y;
        DragPreview? Preview() => AdornerLayer.GetAdornerLayer(tree)!.GetAdorners(tree)?.OfType<DragPreview>().SingleOrDefault();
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

        // A sideways wheel or touchpad. Windows sends the distance, and the place of the mouse on the screen.
        right.ScrollToLeftEnd();
        Pump(TimeSpan.FromMilliseconds(100));
        var place = right.PointToScreen(new Point(150, 30));
        var at = (((int)place.Y & 0xFFFF) << 16) | ((int)place.X & 0xFFFF);
        SendMessage(new WindowInteropHelper(window).Handle, 0x020E, 120 << 16, at);
        Pump(TimeSpan.FromMilliseconds(100));
        Assert.Equal(48, right.HorizontalOffset);
        SendMessage(new WindowInteropHelper(window).Handle, 0x020E, -120 << 16, at);
        Pump(TimeSpan.FromMilliseconds(100));
        Assert.Equal(0, right.HorizontalOffset);

        ScrollViewer Side(string name) => Find<ScrollViewer>(Find<ItemsControl>(window, c => c.Name == name)!)!;
    }

    [DllImport("user32.dll")]
    private static extern nint SendMessage(nint window, int message, nint wParam, nint lParam);

    private static void CheckOutput(Window window, MainViewModel main)
    {
        main.Output.ClearCommand.Execute(null);
        main.Session.Write("one\ntwo", OutputKind.Error);
        main.Session.Write("three", OutputKind.Warning);
        Pump(TimeSpan.FromMilliseconds(100));
        var box = Find<OutputBox>(window)!;
        var blocks = box.Document.Blocks.ToList();
        Assert.Equal(["Bad", "Bad", "Text", "Info", "Text"], blocks.Select(b => new[] { "Bad", "Info", "Text" }.Single(n => ReferenceEquals(window.FindResource(n), b.Foreground))));

        box.SelectAll();
        Assert.Matches(@"^\S+  one\r\n\S+  two\r\n\r\n\S+  three\r\n", box.Selection.Text);
        for (var i = 0; i < 1000; i++) main.Session.Write("more");
        Pump(TimeSpan.FromMilliseconds(300));
        Assert.Equal(main.Output.Lines.Count, box.Document.Blocks.Count);
        Assert.Equal(box.ExtentHeight - box.ViewportHeight, box.VerticalOffset, 1.0);
        main.Output.ClearCommand.Execute(null);
        Assert.Empty(box.Document.Blocks);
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
