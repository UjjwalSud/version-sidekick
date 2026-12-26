using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace VersionSidekick.App.Behaviors;

/// <summary>Moves the keyboard focus to an element when it appears.</summary>
public static class FocusBehavior
{
    public static readonly DependencyProperty WhenShownProperty = DependencyProperty.RegisterAttached(
        "WhenShown", typeof(bool), typeof(FocusBehavior), new PropertyMetadata(false, OnChanged));

    public static bool GetWhenShown(DependencyObject element) => (bool)element.GetValue(WhenShownProperty);

    public static void SetWhenShown(DependencyObject element, bool value) => element.SetValue(WhenShownProperty, value);

    private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var element = (UIElement)d;
        element.IsVisibleChanged += (_, args) =>
        {
            if (args.NewValue is true) element.Dispatcher.BeginInvoke(DispatcherPriority.Input, () => Keyboard.Focus(element));
        };
    }
}
