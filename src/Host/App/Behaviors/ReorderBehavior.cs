using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using VersionSidekick.App.Controls;
using VersionSidekick.Presentation.Explorer;

namespace VersionSidekick.App.Behaviors;

/// <summary>Lets the user drag the top rows of a tree to another place. The ViewModel only learns about the result.</summary>
public sealed class ReorderBehavior
{
    /// <summary>Close to the top or bottom, the tree scrolls while dragging.</summary>
    private const double ScrollEdge = 12;

    /// <summary>Runs with a <see cref="NodeMove"/> when a row is dropped. While it cannot run, nothing can be dragged.</summary>
    public static readonly DependencyProperty MoveCommandProperty = DependencyProperty.RegisterAttached(
        "MoveCommand", typeof(ICommand), typeof(ReorderBehavior), new PropertyMetadata(null, OnMoveCommandChanged));

    private static readonly DependencyProperty InstanceProperty = DependencyProperty.RegisterAttached(
        "Instance", typeof(ReorderBehavior), typeof(ReorderBehavior));

    private readonly TreeView _tree;
    private TreeViewItem? _row;
    private TreeNodeViewModel? _node;
    private TreeNodeViewModel? _before;
    private Point _start;
    private DragPreview? _preview;

    private ReorderBehavior(TreeView tree)
    {
        _tree = tree;
        tree.PreviewMouseLeftButtonDown += (_, e) => Press(e.OriginalSource as DependencyObject, e.GetPosition(tree));
        tree.PreviewMouseMove += OnMouseMove;
        tree.PreviewMouseLeftButtonUp += (_, e) =>
        {
            e.Handled = IsDragging;
            Drop();
        };
        tree.LostMouseCapture += (_, e) =>
        {
            if (e.OriginalSource == tree) Cancel();
        };
        tree.PreviewKeyDown += (_, e) =>
        {
            if (!IsDragging || e.Key != Key.Escape) return;
            e.Handled = true;
            Cancel();
        };
    }

    public bool IsDragging => _preview is not null;

    public static ICommand? GetMoveCommand(DependencyObject element) => (ICommand?)element.GetValue(MoveCommandProperty);

    public static void SetMoveCommand(DependencyObject element, ICommand? value) => element.SetValue(MoveCommandProperty, value);

    public static ReorderBehavior? Of(TreeView tree) => (ReorderBehavior?)tree.GetValue(InstanceProperty);

    /// <summary>Remembers the top row that was pressed, if any. Rows inside it cannot be dragged.</summary>
    public void Press(DependencyObject? source, Point place)
    {
        Cancel();
        while (source is Visual and not (TreeViewItem or ToggleButton)) source = VisualTreeHelper.GetParent(source);
        if (source is not TreeViewItem row || ItemsControl.ItemsControlFromItemContainer(row) != _tree) return;
        if (GetMoveCommand(_tree)?.CanExecute(null) != true) return;
        (_row, _node, _start) = (row, row.DataContext as TreeNodeViewModel, place);
    }

    /// <summary>Shows the row at the mouse, and where it would land. Outside the tree it cannot be dropped.</summary>
    public void DragTo(Point place)
    {
        if (_node is null) return;
        if (_preview is null)
        {
            if (AdornerLayer.GetAdornerLayer(_tree) is not { } layer) return;
            if (_row?.Template.FindName("PART_Header", _row) is not FrameworkElement header) return;
            layer.Add(_preview = new DragPreview(_tree, header, _start));
            _tree.ForceCursor = true;
        }
        if (!new Rect(_tree.RenderSize).Contains(place))
        {
            _tree.Cursor = Cursors.No;
            _preview.Update(place, null);
            return;
        }
        _tree.Cursor = Cursors.Arrow;
        if (place.Y < ScrollEdge) ScrollBehavior.FindScrollViewer(_tree)?.LineUp();
        else if (place.Y > _tree.ActualHeight - ScrollEdge) ScrollBehavior.FindScrollViewer(_tree)?.LineDown();
        (_before, var line) = FindPlace(place.Y);
        _preview.Update(place, line);
    }

    public void Drop()
    {
        var move = _preview?.HasLine == true ? new NodeMove(_node!, _before) : null;
        Cancel();
        if (move is not null) GetMoveCommand(_tree)?.Execute(move);
    }

    public void Cancel()
    {
        (_row, _node, _before) = (null, null, null);
        if (_preview is null) return;
        AdornerLayer.GetAdornerLayer(_tree)?.Remove(_preview);
        _preview = null;
        _tree.ClearValue(FrameworkElement.CursorProperty);
        _tree.ClearValue(FrameworkElement.ForceCursorProperty);
        _tree.ReleaseMouseCapture();
    }

    private static void OnMoveCommandChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d.GetValue(InstanceProperty) is null) d.SetValue(InstanceProperty, new ReorderBehavior((TreeView)d));
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (_node is null) return;
        if (e.LeftButton != MouseButtonState.Pressed)
        {
            Cancel();
            return;
        }
        var place = e.GetPosition(_tree);
        if (!IsDragging)
        {
            // A click with an unsteady hand is not a drag.
            if (Math.Abs(place.X - _start.X) < SystemParameters.MinimumHorizontalDragDistance
                && Math.Abs(place.Y - _start.Y) < SystemParameters.MinimumVerticalDragDistance) return;
            _tree.CaptureMouse();
        }
        DragTo(place);
        e.Handled = true;
    }

    /// <summary>The top row that would follow, and where the line goes. An open repository counts with everything below it.</summary>
    private (TreeNodeViewModel? Before, double Line) FindPlace(double place)
    {
        var (next, bottom) = (0, 0.0);
        for (var i = 0; i < _tree.Items.Count; i++)
        {
            // Rows far outside the view have no container.
            if (_tree.ItemContainerGenerator.ContainerFromIndex(i) is not TreeViewItem { IsVisible: true } row) continue;
            var top = row.TranslatePoint(new Point(), _tree).Y;
            if (place < top + (row.ActualHeight / 2)) return ((TreeNodeViewModel)_tree.Items[i]!, top);
            (next, bottom) = (i + 1, top + row.ActualHeight);
        }
        return (next < _tree.Items.Count ? (TreeNodeViewModel)_tree.Items[next]! : null, bottom);
    }
}
