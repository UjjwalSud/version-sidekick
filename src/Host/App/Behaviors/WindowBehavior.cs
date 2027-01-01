using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace VersionSidekick.App.Behaviors;

/// <summary>Window features that XAML cannot express on its own.</summary>
public static class WindowBehavior
{
    /// <summary>Makes the minimize, maximize and close commands work in a custom title bar.</summary>
    public static readonly DependencyProperty HasTitleBarCommandsProperty = DependencyProperty.RegisterAttached(
        "HasTitleBarCommands", typeof(bool), typeof(WindowBehavior), new PropertyMetadata(false, OnTitleBarChanged));

    /// <summary>Runs when the user comes back to the window.</summary>
    public static readonly DependencyProperty ActivatedCommandProperty = DependencyProperty.RegisterAttached(
        "ActivatedCommand", typeof(ICommand), typeof(WindowBehavior), new PropertyMetadata(null, OnActivatedCommandChanged));

    /// <summary>Runs before the window closes, and can stop that with its <see cref="CancelEventArgs"/>.</summary>
    public static readonly DependencyProperty ClosingCommandProperty = DependencyProperty.RegisterAttached(
        "ClosingCommand", typeof(ICommand), typeof(WindowBehavior), new PropertyMetadata(null, OnClosingCommandChanged));

    /// <summary>Closes a dialog when its ViewModel sets a result.</summary>
    public static readonly DependencyProperty DialogResultProperty = DependencyProperty.RegisterAttached(
        "DialogResult", typeof(bool?), typeof(WindowBehavior), new PropertyMetadata(null, (d, e) => ((Window)d).DialogResult = (bool?)e.NewValue));

    public static bool GetHasTitleBarCommands(DependencyObject element) => (bool)element.GetValue(HasTitleBarCommandsProperty);

    public static void SetHasTitleBarCommands(DependencyObject element, bool value) => element.SetValue(HasTitleBarCommandsProperty, value);

    public static ICommand? GetActivatedCommand(DependencyObject element) => (ICommand?)element.GetValue(ActivatedCommandProperty);

    public static void SetActivatedCommand(DependencyObject element, ICommand? value) => element.SetValue(ActivatedCommandProperty, value);

    public static ICommand? GetClosingCommand(DependencyObject element) => (ICommand?)element.GetValue(ClosingCommandProperty);

    public static void SetClosingCommand(DependencyObject element, ICommand? value) => element.SetValue(ClosingCommandProperty, value);

    public static bool? GetDialogResult(DependencyObject element) => (bool?)element.GetValue(DialogResultProperty);

    public static void SetDialogResult(DependencyObject element, bool? value) => element.SetValue(DialogResultProperty, value);

    private static void OnActivatedCommandChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var window = (Window)d;
        window.Activated -= OnActivated;
        if (e.NewValue is not null) window.Activated += OnActivated;
    }

    /// <summary>Waits until the window is open and drawn. Work at the moment of activation can stop a minimized window from opening.</summary>
    private static void OnActivated(object? sender, EventArgs e)
    {
        var window = (Window)sender!;
        window.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, () =>
        {
            if (window.IsActive && window.WindowState != WindowState.Minimized) GetActivatedCommand(window)?.Execute(null);
        });
    }

    private static void OnClosingCommandChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var window = (Window)d;
        window.Closing -= OnClosing;
        if (e.NewValue is not null) window.Closing += OnClosing;
    }

    private static void OnClosing(object? sender, CancelEventArgs e) => GetClosingCommand((Window)sender!)?.Execute(e);

    private static void OnTitleBarChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var window = (Window)d;
        Add(SystemCommands.MinimizeWindowCommand, () => SystemCommands.MinimizeWindow(window));
        Add(SystemCommands.MaximizeWindowCommand, () => SystemCommands.MaximizeWindow(window));
        Add(SystemCommands.RestoreWindowCommand, () => SystemCommands.RestoreWindow(window));
        Add(SystemCommands.CloseWindowCommand, () => SystemCommands.CloseWindow(window));

        void Add(ICommand command, Action action) => window.CommandBindings.Add(new CommandBinding(command, (_, _) => action()));
    }
}
