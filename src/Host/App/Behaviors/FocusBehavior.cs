using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace VersionSidekick.App.Behaviors;

/// <summary>Moves the keyboard focus to where the user expects it.</summary>
public static class FocusBehavior
{
    /// <summary>Focuses an element when it appears.</summary>
    public static readonly DependencyProperty WhenShownProperty = DependencyProperty.RegisterAttached(
        "WhenShown", typeof(bool), typeof(FocusBehavior), new PropertyMetadata(false, OnChanged));

    /// <summary>Focuses the selected row when a list gets the focus itself, which happens when its rows are replaced.</summary>
    public static readonly DependencyProperty OnSelectedRowProperty = DependencyProperty.RegisterAttached(
        "OnSelectedRow", typeof(bool), typeof(FocusBehavior), new PropertyMetadata(false, OnSelectedRowChanged));

    public static bool GetWhenShown(DependencyObject element) => (bool)element.GetValue(WhenShownProperty);

    public static void SetWhenShown(DependencyObject element, bool value) => element.SetValue(WhenShownProperty, value);

    public static bool GetOnSelectedRow(DependencyObject element) => (bool)element.GetValue(OnSelectedRowProperty);

    public static void SetOnSelectedRow(DependencyObject element, bool value) => element.SetValue(OnSelectedRowProperty, value);

    private static void OnSelectedRowChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var list = (ListBox)d;
        list.GotKeyboardFocus += (_, args) =>
        {
            if (args.NewFocus == list) list.Dispatcher.BeginInvoke(DispatcherPriority.Input, FocusRow);
        };

        void FocusRow()
        {
            if (list.IsKeyboardFocused && list.ItemContainerGenerator.ContainerFromItem(list.SelectedItem) is ListBoxItem row) row.Focus();
        }
    }

    private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var element = (UIElement)d;
        element.IsVisibleChanged += (_, args) =>
        {
            if (args.NewValue is true) element.Dispatcher.BeginInvoke(DispatcherPriority.Input, () => Keyboard.Focus(element));
        };
    }
}
