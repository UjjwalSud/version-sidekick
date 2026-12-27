using System.Collections;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using VersionSidekick.App.Behaviors;
using VersionSidekick.Presentation.Diffs;

namespace VersionSidekick.App.Controls;

/// <summary>
/// A list of code lines, where any part of the code can be selected with the mouse or the keyboard, and copied.
/// All rows must have the same height, and the part with the line number must be named <see cref="NumberPart"/>.
/// </summary>
public class CodeList : ItemsControl
{
    private const string NumberPart = "LineNumber";

    /// <summary>Runs with the <see cref="CodeSelection"/>.</summary>
    public static readonly DependencyProperty CopyCommandProperty = DependencyProperty.Register(nameof(CopyCommand), typeof(ICommand), typeof(CodeList));

    /// <summary>Inherited by the lines, which draw it.</summary>
    public static readonly DependencyProperty SelectionProperty = DependencyProperty.RegisterAttached(nameof(Selection), typeof(CodeSelection), typeof(CodeList),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Keeps scrolling while the mouse is held still outside the list.</summary>
    private readonly DispatcherTimer _scrolling;

    /// <summary>The first line when whole lines are being selected.</summary>
    private int? _firstLine;
    private CodePosition _pressed;
    private bool _hasMoved;

    /// <summary>The column to return to when the caret moves over shorter lines.</summary>
    private int _column;

    public CodeList()
    {
        Focusable = true;
        _scrolling = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(40) };
        _scrolling.Tick += (_, _) => DragTo(Mouse.GetPosition(this));
        CommandBindings.Add(new CommandBinding(ApplicationCommands.Copy, (_, _) => CopyCommand?.Execute(Selection), (_, e) => e.CanExecute = Selection is { IsEmpty: false }));
        CommandBindings.Add(new CommandBinding(ApplicationCommands.SelectAll, (_, _) => Select(CodeSelection.All(Lines)), (_, e) => e.CanExecute = Lines.Count > 0));
    }

    public ICommand? CopyCommand
    {
        get => (ICommand?)GetValue(CopyCommandProperty);
        set => SetValue(CopyCommandProperty, value);
    }

    public CodeSelection? Selection => (CodeSelection?)GetValue(SelectionProperty);

    private IReadOnlyList<DiffLineViewModel> Lines => ItemsSource as IReadOnlyList<DiffLineViewModel> ?? [];

    private ScrollViewer? Scroll => field ??= FindChild<ScrollViewer>(this);

    private double RowHeight => Scroll!.ExtentHeight / Math.Max(Lines.Count, 1);

    /// <summary>Starts a selection at a place in this list, as a mouse click does.</summary>
    /// <param name="clicks">2 selects a word.</param>
    /// <param name="extend">Keeps the start of the present selection, as with the Shift key.</param>
    public void Press(Point place, int clicks = 1, bool extend = false)
    {
        if (GetPosition(place) is not { } position) return;
        (_pressed, _hasMoved) = (position, false);
        var isNumber = IsOnNumber(place);
        _firstLine = isNumber ? extend && Selection is { } old ? old.Anchor.Line : position.Line : null;
        if (_firstLine is { } first) Select(CodeSelection.Lines(Lines, first, position.Line));
        else if (extend && Selection is { } selection) Select(selection.ExtendTo(position));
        else if (clicks == 2) Select(CodeSelection.Word(Lines, position));
        else Select(new CodeSelection(Lines, position, position));
    }

    /// <summary>Extends the selection to a place, and scrolls if it is outside the list.</summary>
    public void DragTo(Point place)
    {
        if (Selection is not { } selection || Scroll is not { } scroll) return;
        // A double click must not lose its word when the mouse is not moved.
        if (GetPosition(place) is { } position && (_hasMoved || position != _pressed))
        {
            _hasMoved = true;
            Select(_firstLine is { } first ? CodeSelection.Lines(Lines, first, position.Line) : selection.ExtendTo(position));
        }
        var (right, down) = (Beyond(place.X, scroll.ViewportWidth), Beyond(place.Y, scroll.ViewportHeight));
        if (right != 0) scroll.ScrollToHorizontalOffset(scroll.HorizontalOffset + right);
        if (down != 0) scroll.ScrollToVerticalOffset(scroll.VerticalOffset + down);
    }

    protected override void OnItemsSourceChanged(IEnumerable oldValue, IEnumerable newValue)
    {
        base.OnItemsSourceChanged(oldValue, newValue);
        ClearValue(SelectionProperty);
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        Focus();
        Press(e.GetPosition(this), e.ClickCount, Keyboard.Modifiers.HasFlag(ModifierKeys.Shift));
        if (CaptureMouse()) _scrolling.Start();
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        // Outside the list the timer does it, so that the speed does not depend on moving the mouse.
        if (IsMouseCaptured && IsInside(e.GetPosition(this))) DragTo(e.GetPosition(this));
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        ReleaseMouseCapture();
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        _scrolling.Stop();
    }

    protected override void OnMouseRightButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseRightButtonDown(e);
        Focus();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || Lines.Count == 0 || Scroll is not { } scroll) return;
        var isControl = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
        e.Handled = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? ExtendBy(e.Key, isControl) : ScrollBy(scroll, e.Key);
    }

    /// <summary>Extends the selection with a key. Returns false for other keys.</summary>
    public bool ExtendBy(Key key, bool isControl = false)
    {
        var selection = Selection ?? new CodeSelection(Lines, default, default);
        var (line, column) = selection.Caret;
        var columns = Lines[line].Columns;
        var page = Math.Max(1, (int)(Scroll!.ViewportHeight / RowHeight) - 1);
        var last = Lines.Count - 1;
        CodePosition? target = key switch
        {
            Key.Left when column == 0 && line > 0 => EndOf(line - 1),
            Key.Left => new(line, columns.Previous(column)),
            Key.Right when column >= EndOf(line).Column && line < last => new(line + 1, 0),
            Key.Right => new(line, columns.Next(column)),
            Key.Up => InLine(line - 1),
            Key.Down => InLine(line + 1),
            Key.PageUp => InLine(line - page),
            Key.PageDown => InLine(line + page),
            Key.Home => new(isControl ? 0 : line, 0),
            Key.End => EndOf(isControl ? last : line),
            _ => null,
        };
        if (target is not { } caret) return false;
        var kept = _column;
        Select(selection.ExtendTo(caret));
        if (key is Key.Up or Key.Down or Key.PageUp or Key.PageDown) _column = kept;
        ShowCaret(caret);
        return true;

        CodePosition InLine(int index)
        {
            index = Math.Clamp(index, 0, last);
            return new(index, Lines[index].IsCode ? Lines[index].Columns.Snap(_column) : 0);
        }
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new CodeListPeer(this);

    private static bool ScrollBy(ScrollViewer scroll, Key key)
    {
        Action? action = key switch
        {
            Key.Up => scroll.LineUp,
            Key.Down => scroll.LineDown,
            Key.Left => scroll.LineLeft,
            Key.Right => scroll.LineRight,
            Key.PageUp => scroll.PageUp,
            Key.PageDown => scroll.PageDown,
            Key.Home => scroll.ScrollToHome,
            Key.End => scroll.ScrollToEnd,
            _ => null,
        };
        action?.Invoke();
        return action is not null;
    }

    /// <summary>How far to scroll for a place outside the list: more when it is further away.</summary>
    private static double Beyond(double place, double size) => place < 0 ? Math.Max(place, -200) : place > size ? Math.Min(place - size, 200) : 0;

    private static T? FindChild<T>(DependencyObject parent) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if ((child as T ?? FindChild<T>(child)) is { } found) return found;
        }
        return null;
    }

    private bool IsInside(Point place) => Scroll is { } scroll && Beyond(place.X, scroll.ViewportWidth) == 0 && Beyond(place.Y, scroll.ViewportHeight) == 0;

    private bool IsOnNumber(Point place)
    {
        for (var element = InputHitTest(place) as DependencyObject; element is not null && element != this; element = VisualTreeHelper.GetParent(element))
            if (element is FrameworkElement { Name: NumberPart }) return true;
        return false;
    }

    /// <summary>Of two lists side by side, only one has a selection, so that it is clear what will be copied.</summary>
    private void Select(CodeSelection selection)
    {
        _column = selection.Caret.Column;
        SetValue(SelectionProperty, selection);
        ScrollBehavior.GetPartner(this)?.ClearValue(SelectionProperty);
    }

    /// <summary>The closest position to a place, also if that is outside the list.</summary>
    private CodePosition? GetPosition(Point place)
    {
        if (Scroll is not { } scroll || Lines.Count == 0 || scroll.ViewportHeight <= 0) return null;
        var y = Math.Clamp(place.Y, 0, scroll.ViewportHeight - 1) + scroll.VerticalOffset;
        var line = Math.Clamp((int)(y / RowHeight), 0, Lines.Count - 1);
        if (GetLine(line) is not { } code) return null;
        var x = Math.Clamp(place.X, 0, scroll.ViewportWidth);
        return new CodePosition(line, code.GetColumn(TranslatePoint(new Point(x, 0), code).X));
    }

    /// <summary>The control that shows a line, or null when it is not in view.</summary>
    private CodeLine? GetLine(int index) =>
        ItemContainerGenerator.ContainerFromIndex(index) is { } row ? FindChild<CodeLine>(row) : null;

    private CodePosition EndOf(int line) => new(line, Lines[line].IsCode ? Lines[line].Text.Length : 0);

    private void ShowCaret(CodePosition caret)
    {
        var top = caret.Line * RowHeight;
        if (top < Scroll!.VerticalOffset) Scroll.ScrollToVerticalOffset(top);
        else if (top + RowHeight > Scroll.VerticalOffset + Scroll.ViewportHeight) Scroll.ScrollToVerticalOffset(top + RowHeight - Scroll.ViewportHeight);
        Scroll.UpdateLayout();
        if (GetLine(caret.Line) is not { } code) return;
        var x = code.TranslatePoint(new Point(code.GetX(caret.Column), 0), this).X;
        // At the start of a line, its number is shown too.
        if (caret.Column == 0) Scroll.ScrollToHorizontalOffset(0);
        else if (x < 0 || x > Scroll.ViewportWidth) Scroll.ScrollToHorizontalOffset(Scroll.HorizontalOffset + x - (Scroll.ViewportWidth / 2));
    }

    /// <summary>Gives the list its name for screen readers.</summary>
    private sealed class CodeListPeer(CodeList owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.List;
    }
}
