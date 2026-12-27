using System.Globalization;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using VersionSidekick.Presentation.Diffs;

namespace VersionSidekick.App.Controls;

/// <summary>Draws one line of code with syntax colours, indent guides and the selected part.</summary>
public class CodeLine : FrameworkElement
{
    private const int GuideColumns = 4;
    private const double SelectionOpacity = 0.25;

    public static readonly DependencyProperty LineProperty = DependencyProperty.Register(nameof(Line), typeof(DiffLineViewModel), typeof(CodeLine),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender, OnTextChanged));

    // Declared so that a theme change, which changes the text colour, redraws the line.
    public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(typeof(CodeLine),
        new FrameworkPropertyMetadata(Brushes.Black, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender, OnTextChanged));

    /// <summary>Comes from the <see cref="CodeList"/>.</summary>
    public static readonly DependencyProperty SelectionProperty = CodeList.SelectionProperty.AddOwner(typeof(CodeLine),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits, (d, _) => ((CodeLine)d).OnSelectionChanged()));

    /// <summary>Drawn over the text, so that selecting does not draw the text again. That takes long for a very long line.</summary>
    private readonly DrawingVisual _selection = new() { Opacity = SelectionOpacity };
    private FormattedText? _text;
    private double _columnWidth;
    private bool _hasEqualWidths;
    private CodeRange? _drawnRange;

    public CodeLine() => AddVisualChild(_selection);

    public DiffLineViewModel? Line
    {
        get => (DiffLineViewModel?)GetValue(LineProperty);
        set => SetValue(LineProperty, value);
    }

    /// <summary>Kept, because a very long line takes long to lay out.</summary>
    private FormattedText Text
    {
        get
        {
            if (_text is null)
            {
                var text = Line?.Text ?? "";
                _text = Format(text);
                _columnWidth = Format(" ").WidthIncludingTrailingWhitespace;
                _hasEqualWidths = !text.AsSpan().ContainsAnyExceptInRange(' ', '~') && Math.Abs(Format("iW").Width - (2 * _columnWidth)) < 0.1;
            }
            return _text;
        }
    }

    /// <summary>The column closest to a horizontal place in this element.</summary>
    public int GetColumn(double x)
    {
        if (Line is not { IsCode: true } line || x <= 0) return 0;
        if (x >= Text.WidthIncludingTrailingWhitespace) return line.Text.Length;
        if (_hasEqualWidths) return line.Columns.Snap((int)Math.Round(x / _columnWidth));

        // The last place that is not to the right of x, then the closer of its two sides.
        int low = 0, high = line.Text.Length;
        while (high - low > 1)
        {
            var middle = (low + high) / 2;
            if (GetX(middle) <= x) low = middle;
            else high = middle;
        }
        // Up to the start of a tab or a character that is stored as several.
        var before = line.Columns.Previous(low + 1);
        var after = line.Columns.Next(before);
        return x - GetX(before) < GetX(after) - x ? before : after;
    }

    /// <summary>The horizontal place of a column.</summary>
    public double GetX(int column)
    {
        var width = Text.WidthIncludingTrailingWhitespace;
        if (_hasEqualWidths) return Math.Min(column * _columnWidth, width);
        return column >= Line!.Text.Length ? width : column == 0 ? 0 : Format(Line.Text[..column]).WidthIncludingTrailingWhitespace;
    }

    protected override int VisualChildrenCount => 1;

    protected override Visual GetVisualChild(int index) => _selection;

    protected override Size MeasureOverride(Size availableSize) => new(Text.WidthIncludingTrailingWhitespace, Text.Height);

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        _text = null;
        base.OnDpiChanged(oldDpi, newDpi);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        DrawSelection(GetRange());
        if (Line is not { } line) return;
        var text = Text;

        if (line.Indent > GuideColumns && TryFindResource("Code.Guide") is Brush guide)
        {
            for (var i = GuideColumns; i < line.Indent; i += GuideColumns)
                drawingContext.DrawRectangle(guide, null, new Rect(Math.Round(i * _columnWidth), 0, 1, ActualHeight));
        }

        foreach (var token in line.Tokens)
            if (token.Kind != TokenKind.Plain && TryFindResource("Code." + token.Kind) is Brush brush)
                text.SetForegroundBrush(brush, token.Start, token.Length);
        drawingContext.DrawText(text, new Point(0, Math.Round((ActualHeight - text.Height) / 2)));
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new CodeLinePeer(this);

    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((CodeLine)d)._text = null;

    /// <summary>While dragging, most lines keep the same selected part and are not drawn again.</summary>
    private void OnSelectionChanged()
    {
        var range = GetRange();
        if (range != _drawnRange) DrawSelection(range);
    }

    private void DrawSelection(CodeRange? selected)
    {
        _drawnRange = selected;
        using var context = _selection.RenderOpen();
        if (selected is not { } range || TryFindResource("Accent") is not Brush accent) return;
        // A selected line end shows as one more column, so that empty lines are seen to be selected.
        var start = GetX(range.Start);
        context.DrawRectangle(accent, null, new Rect(start, 0, GetX(range.End) - start + (range.Continues ? _columnWidth : 0), ActualHeight));
    }

    private CodeRange? GetRange()
    {
        // The row is asked for its place each time, because rows are reused for other lines while scrolling.
        if (GetValue(SelectionProperty) is not CodeSelection selection || TemplatedParent is not { } row) return null;
        var index = ItemsControl.ItemsControlFromItemContainer(row)?.ItemContainerGenerator.IndexFromContainer(row) ?? -1;
        return index < 0 ? null : selection.GetRange(index);
    }

    private FormattedText Format(string text) => new(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
        new Typeface(TextElement.GetFontFamily(this), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), TextElement.GetFontSize(this),
        (Brush)GetValue(ForegroundProperty), null, TextOptions.GetTextFormattingMode(this), VisualTreeHelper.GetDpi(this).PixelsPerDip)
    {
        // Windows wraps lines of more than about 9,600 characters. Only their start is shown, followed by "…".
        MaxLineCount = 1,
    };

    /// <summary>Lets screen readers read the line.</summary>
    private sealed class CodeLinePeer(CodeLine owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override string GetNameCore() => owner.Line?.Text ?? "";

        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;
    }
}
