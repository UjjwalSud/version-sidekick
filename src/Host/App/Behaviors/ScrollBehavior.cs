using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace VersionSidekick.App.Behaviors;

/// <summary>Scrolling features that XAML cannot express on its own.</summary>
public static class ScrollBehavior
{
    private const int HorizontalWheelMessage = 0x020E;

    /// <summary>One step of a mouse wheel, as Windows counts it, and how far it scrolls.</summary>
    private const double WheelStep = 120, WheelDistance = 48;

    /// <summary>For a window: Shift+wheel, and a sideways wheel or touchpad, scroll sideways what is under the mouse. WPF does neither.</summary>
    public static readonly DependencyProperty ScrollsSidewaysProperty = DependencyProperty.RegisterAttached(
        "ScrollsSideways", typeof(bool), typeof(ScrollBehavior), new PropertyMetadata(false, OnScrollsSidewaysChanged));

    /// <summary>Runs when a list is scrolled near its end.</summary>
    public static readonly DependencyProperty LoadMoreCommandProperty = DependencyProperty.RegisterAttached(
        "LoadMoreCommand", typeof(ICommand), typeof(ScrollBehavior), new PropertyMetadata(null, (d, e) => Listen(d, e, OnLoadMore)));

    /// <summary>Another list that scrolls together with this one.</summary>
    public static readonly DependencyProperty PartnerProperty = DependencyProperty.RegisterAttached(
        "Partner", typeof(UIElement), typeof(ScrollBehavior), new PropertyMetadata(null, (d, e) => Listen(d, e, OnPartner)));

    /// <summary>Scrolls to the newest line whenever one is added.</summary>
    public static readonly DependencyProperty KeepAtEndProperty = DependencyProperty.RegisterAttached(
        "KeepAtEnd", typeof(bool), typeof(ScrollBehavior), new PropertyMetadata(false, (d, e) => Listen(d, e, OnKeepAtEnd)));

    /// <summary>Scrolls to the selected item when it is chosen from elsewhere, such as with the arrow keys in a search box.</summary>
    public static readonly DependencyProperty ShowsSelectedProperty = DependencyProperty.RegisterAttached(
        "ShowsSelected", typeof(bool), typeof(ScrollBehavior), new PropertyMetadata(false, OnShowsSelectedChanged));

    public static bool GetScrollsSideways(DependencyObject element) => (bool)element.GetValue(ScrollsSidewaysProperty);

    public static void SetScrollsSideways(DependencyObject element, bool value) => element.SetValue(ScrollsSidewaysProperty, value);

    public static ICommand? GetLoadMoreCommand(DependencyObject element) => (ICommand?)element.GetValue(LoadMoreCommandProperty);

    public static void SetLoadMoreCommand(DependencyObject element, ICommand? value) => element.SetValue(LoadMoreCommandProperty, value);

    public static UIElement? GetPartner(DependencyObject element) => (UIElement?)element.GetValue(PartnerProperty);

    public static void SetPartner(DependencyObject element, UIElement? value) => element.SetValue(PartnerProperty, value);

    public static bool GetKeepAtEnd(DependencyObject element) => (bool)element.GetValue(KeepAtEndProperty);

    public static void SetKeepAtEnd(DependencyObject element, bool value) => element.SetValue(KeepAtEndProperty, value);

    public static bool GetShowsSelected(DependencyObject element) => (bool)element.GetValue(ShowsSelectedProperty);

    public static void SetShowsSelected(DependencyObject element, bool value) => element.SetValue(ShowsSelectedProperty, value);

    private static void OnScrollsSidewaysChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var window = (Window)d;
        window.PreviewMouseWheel += (_, args) =>
        {
            if (Keyboard.Modifiers == ModifierKeys.Shift) args.Handled = ScrollSideways(args.OriginalSource, -args.Delta);
        };
        window.SourceInitialized += (_, _) => ((HwndSource)PresentationSource.FromVisual(window)!).AddHook(OnMessage);

        nint OnMessage(nint handle, int message, nint wParam, nint lParam, ref bool handled)
        {
            if (message != HorizontalWheelMessage) return 0;
            // The upper half has the distance, and the two halves of the other value have the place on the screen.
            var place = window.PointFromScreen(new Point((short)(lParam & 0xFFFF), (short)((lParam >> 16) & 0xFFFF)));
            handled = ScrollSideways(window.InputHitTest(place), (short)((wParam >> 16) & 0xFFFF));
            return 0;
        }
    }

    /// <summary>Returns false if nothing around the element can scroll sideways.</summary>
    private static bool ScrollSideways(object? source, double distance)
    {
        for (var element = source as DependencyObject; element is not null; element = Parent(element))
        {
            if (element is not ScrollViewer { ScrollableWidth: > 0, ComputedHorizontalScrollBarVisibility: Visibility.Visible } scroll) continue;
            scroll.ScrollToHorizontalOffset(scroll.HorizontalOffset + (distance / WheelStep * WheelDistance));
            return true;
        }
        return false;

        // Text, such as a Run, is not part of the visual tree.
        static DependencyObject? Parent(DependencyObject element) =>
            element is Visual ? VisualTreeHelper.GetParent(element) : LogicalTreeHelper.GetParent(element);
    }

    private static void OnShowsSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var list = (ListBox)d;
        list.SelectionChanged += (_, _) =>
        {
            if (list.SelectedItem is { } item) list.ScrollIntoView(item);
        };
    }

    private static void Listen(DependencyObject d, DependencyPropertyChangedEventArgs e, ScrollChangedEventHandler handler)
    {
        var element = (UIElement)d;
        element.RemoveHandler(ScrollViewer.ScrollChangedEvent, handler);
        if (e.NewValue is not (null or false)) element.AddHandler(ScrollViewer.ScrollChangedEvent, handler);
    }

    private static void OnLoadMore(object sender, ScrollChangedEventArgs e)
    {
        if (e.ViewportHeight > 0 && e.VerticalChange > 0 && e.VerticalOffset + (2 * e.ViewportHeight) >= e.ExtentHeight)
            GetLoadMoreCommand((DependencyObject)sender)?.Execute(null);
    }

    private static void OnPartner(object sender, ScrollChangedEventArgs e)
    {
        if (e.VerticalChange == 0 && e.HorizontalChange == 0) return;
        if (FindScrollViewer(GetPartner((DependencyObject)sender)) is not { } partner) return;
        if (e.VerticalChange != 0 && Leads(e.VerticalOffset, e.ExtentHeight - e.ViewportHeight, partner.VerticalOffset))
            partner.ScrollToVerticalOffset(e.VerticalOffset);
        if (e.HorizontalChange != 0 && Leads(e.HorizontalOffset, e.ExtentWidth - e.ViewportWidth, partner.HorizontalOffset))
            partner.ScrollToHorizontalOffset(e.HorizontalOffset);
    }

    // A shorter list that has reached its end must not pull the longer one back.
    private static bool Leads(double offset, double end, double partnerOffset) => offset < end - 0.5 || partnerOffset <= offset;

    private static void OnKeepAtEnd(object sender, ScrollChangedEventArgs e)
    {
        if (e.ExtentHeightChange > 0) (e.OriginalSource as ScrollViewer)?.ScrollToEnd();
    }

    private static ScrollViewer? FindScrollViewer(DependencyObject? element)
    {
        if (element is null or ScrollViewer) return element as ScrollViewer;
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(element); i++)
            if (FindScrollViewer(VisualTreeHelper.GetChild(element, i)) is { } found) return found;
        return null;
    }
}
