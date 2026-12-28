using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using VersionSidekick.Presentation.Output;

namespace VersionSidekick.App.Controls;

/// <summary>Shows output lines in the colour of their kind, as text that can be selected and copied.</summary>
public class OutputBox : RichTextBox
{
    public static readonly DependencyProperty LinesProperty = DependencyProperty.Register(nameof(Lines), typeof(IReadOnlyList<OutputLineViewModel>), typeof(OutputBox),
        new PropertyMetadata(null, (d, e) => ((OutputBox)d).OnLinesChanged(e.OldValue, e.NewValue)));

    public OutputBox()
    {
        IsReadOnly = true;
        IsUndoEnabled = false;
        AllowDrop = false;
        Document = new FlowDocument { PagePadding = new Thickness(0) };
    }

    public IReadOnlyList<OutputLineViewModel>? Lines
    {
        get => (IReadOnlyList<OutputLineViewModel>?)GetValue(LinesProperty);
        set => SetValue(LinesProperty, value);
    }

    private static Paragraph Create(OutputLineViewModel line)
    {
        var paragraph = new Paragraph(new Run(line.Text)) { Margin = new Thickness(0) };
        // A reference, so that a theme change also reaches the lines that are already there.
        paragraph.SetResourceReference(TextElement.ForegroundProperty, line.Kind switch
        {
            OutputKind.Error => "Bad",
            OutputKind.Warning => "Info",
            _ => "Text",
        });
        return paragraph;
    }

    private void OnLinesChanged(object? oldLines, object? newLines)
    {
        if (oldLines is INotifyCollectionChanged old) old.CollectionChanged -= OnCollectionChanged;
        if (newLines is INotifyCollectionChanged changing) changing.CollectionChanged += OnCollectionChanged;
        Reload();
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // Lines are only added at the end and removed at the start, which keeps the user's selection.
        if (e.Action == NotifyCollectionChangedAction.Add && e.NewStartingIndex == Document.Blocks.Count)
            Document.Blocks.AddRange(e.NewItems!.Cast<OutputLineViewModel>().Select(Create).ToList());
        else if (e.Action == NotifyCollectionChangedAction.Remove && e.OldStartingIndex == 0 && e.OldItems!.Count == 1)
            Document.Blocks.Remove(Document.Blocks.FirstBlock);
        else Reload();
    }

    private void Reload()
    {
        Document.Blocks.Clear();
        Document.Blocks.AddRange((Lines ?? []).Select(Create).ToList());
    }
}
