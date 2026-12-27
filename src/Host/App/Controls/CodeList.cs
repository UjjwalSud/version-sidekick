using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using VersionSidekick.App.Behaviors;

namespace VersionSidekick.App.Controls;

/// <summary>A list of code lines. Lines can be selected by clicking, dragging and with the keyboard, and copied.</summary>
public class CodeList : ListBox
{
    /// <summary>Runs with the selected items, in the order they are shown.</summary>
    public static readonly DependencyProperty CopyCommandProperty = DependencyProperty.Register(nameof(CopyCommand), typeof(ICommand), typeof(CodeList));

    private object? _dragStart;
    private bool _isExtending;

    public CodeList()
    {
        SelectionMode = SelectionMode.Extended;
        CommandBindings.Add(new CommandBinding(ApplicationCommands.Copy, (_, _) => Copy(), (_, e) => e.CanExecute = SelectedItems.Count > 0));
    }

    public ICommand? CopyCommand
    {
        get => (ICommand?)GetValue(CopyCommandProperty);
        set => SetValue(CopyCommandProperty, value);
    }

    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        var row = e.OriginalSource is DependencyObject source ? ContainerFromElement(source) : null;
        _dragStart = row is not null && Keyboard.Modifiers == ModifierKeys.None ? ItemContainerGenerator.ItemFromContainer(row) : null;
        base.OnPreviewMouseLeftButtonDown(e);
    }

    protected override void OnSelectionChanged(SelectionChangedEventArgs e)
    {
        base.OnSelectionChanged(e);
        if (_isExtending) return;
        // Of two lists side by side, only one has a selection, so that it is clear what will be copied.
        if (e.AddedItems.Count > 0) (ScrollBehavior.GetPartner(this) as ListBox)?.UnselectAll();
        // While dragging, the standard list selects only the line under the mouse.
        if (IsMouseCaptured && SelectedItems.Count == 1 && _dragStart is { } start && start != SelectedItem) SelectRange(start, SelectedItem);
    }

    /// <summary>Selects two lines and all lines between them.</summary>
    protected void SelectRange(object from, object to)
    {
        int first = Items.IndexOf(from), last = Items.IndexOf(to);
        if (first < 0 || last < 0) return;
        _isExtending = true;
        SetSelectedItems(Enumerable.Range(Math.Min(first, last), Math.Abs(last - first) + 1).Select(i => Items[i]).ToList());
        _isExtending = false;
    }

    private void Copy()
    {
        // Items are kept in the order they were selected.
        var selected = SelectedItems.Cast<object>().ToHashSet();
        CopyCommand?.Execute(Items.Cast<object>().Where(selected.Contains).ToList());
    }
}
