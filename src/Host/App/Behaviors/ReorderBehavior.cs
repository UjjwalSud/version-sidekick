using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using VersionSidekick.App.Controls;
using VersionSidekick.Presentation.Explorer;

namespace VersionSidekick.App.Behaviors;

/// <summary>Lets the user drag repositories and folders in the explorer. The ViewModel only learns about the result.</summary>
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
    private NodeMove? _move;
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

    /// <summary>Remembers the row that was pressed, if it can be dragged.</summary>
    public void Press(DependencyObject? source, Point place)
    {
        Cancel();
        while (source is Visual and not (TreeViewItem or ToggleButton)) source = VisualTreeHelper.GetParent(source);
        if (source is not TreeViewItem { DataContext: TreeNodeViewModel { CanMove: true } node } row) return;
        if (GetMoveCommand(_tree)?.CanExecute(null) != true) return;
        (_row, _node, _start) = (row, node, place);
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
        (_move, var target) = _node.Folder is null ? PlaceRepository(_node, place.Y) : PlaceFolder(_node, place.Y);
        _preview.Update(place, target);
    }

    public void Drop()
    {
        var move = _preview?.HasTarget == true ? _move : null;
        Cancel();
        if (move is not null) GetMoveCommand(_tree)?.Execute(move);
    }

    public void Cancel()
    {
        (_row, _node, _move) = (null, null, null);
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

    /// <summary>Folders stay above the repositories that are in none.</summary>
    private (NodeMove Move, Rect Target) PlaceFolder(TreeNodeViewModel node, double place)
    {
        var (before, line) = FindGap(_tree, place, n => n.Folder is not null);
        return (new NodeMove(node, null, before), line);
    }

    private (NodeMove Move, Rect Target) PlaceRepository(TreeNodeViewModel node, double place)
    {
        foreach (var (folder, row, area) in GetRows(_tree).Where(r => r.Node.Folder is not null))
        {
            if (place < area.Top || place >= area.Bottom) continue;
            // On the folder itself, it goes to the end of the folder.
            var heading = ((FrameworkElement)row.Template.FindName("Row", row)).ActualHeight;
            if (place < area.Top + heading || !folder.IsExpanded) return (new NodeMove(node, folder, null), new Rect(area.X, area.Y, area.Width, heading));
            var (inside, insideLine) = FindGap(row, place, _ => true);
            return (new NodeMove(node, folder, inside), insideLine);
        }
        var (before, line) = FindGap(_tree, place, n => n.Folder is null);
        return (new NodeMove(node, null, before), line);
    }

    /// <summary>The row that would follow, and where the line goes. A row counts with everything below it.</summary>
    private (TreeNodeViewModel? Before, Rect Line) FindGap(ItemsControl parent, double place, Func<TreeNodeViewModel, bool> isSibling)
    {
        TreeNodeViewModel? last = null;
        var line = new Rect();
        foreach (var (node, _, area) in GetRows(parent))
        {
            if (!isSibling(node))
            {
                // Repositories without a folder start below the last folder.
                if (last is null) line = new Rect(area.X, area.Bottom, area.Width, 0);
                continue;
            }
            if (place < area.Top + (area.Height / 2)) return (node, new Rect(area.X, area.Top, area.Width, 0));
            (last, line) = (node, new Rect(area.X, area.Bottom, area.Width, 0));
        }
        // The next one can be far outside the view.
        return (parent.Items.Cast<TreeNodeViewModel>().SkipWhile(n => last is not null && n != last).Skip(last is null ? 0 : 1).FirstOrDefault(isSibling), line);
    }

    /// <summary>The rows directly below, with their place in the tree. Those far outside the view have none.</summary>
    private IEnumerable<(TreeNodeViewModel Node, TreeViewItem Row, Rect Area)> GetRows(ItemsControl parent)
    {
        for (var i = 0; i < parent.Items.Count; i++)
        {
            if (parent.ItemContainerGenerator.ContainerFromIndex(i) is TreeViewItem { IsVisible: true } row)
                yield return ((TreeNodeViewModel)parent.Items[i]!, row, new Rect(row.TranslatePoint(new Point(), _tree), row.RenderSize));
        }
    }
}
