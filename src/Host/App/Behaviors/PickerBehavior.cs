using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;

namespace VersionSidekick.App.Behaviors;

/// <summary>Lets a click on the button of an open popup close it. Without this, the same click would open it again.</summary>
public static class PickerBehavior
{
    public static readonly DependencyProperty ClosesOnClickProperty = DependencyProperty.RegisterAttached(
        "ClosesOnClick", typeof(bool), typeof(PickerBehavior), new PropertyMetadata(false, OnChanged));

    public static bool GetClosesOnClick(DependencyObject element) => (bool)element.GetValue(ClosesOnClickProperty);

    public static void SetClosesOnClick(DependencyObject element, bool value) => element.SetValue(ClosesOnClickProperty, value);

    private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var button = (ToggleButton)d;
        button.Unchecked += (_, _) =>
        {
            // Ignore the mouse until the click that closed the popup has been handled.
            button.IsHitTestVisible = false;
            button.Dispatcher.BeginInvoke(DispatcherPriority.Background, () => button.IsHitTestVisible = true);
        };
    }
}
