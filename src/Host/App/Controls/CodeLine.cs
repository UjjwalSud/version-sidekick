using System.Globalization;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Documents;
using System.Windows.Media;
using VersionSidekick.Presentation.Diffs;

namespace VersionSidekick.App.Controls;

/// <summary>Draws one line of code with syntax colours and indent guides.</summary>
public class CodeLine : FrameworkElement
{
    private const int GuideColumns = 4;

    public static readonly DependencyProperty LineProperty = DependencyProperty.Register(nameof(Line), typeof(DiffLineViewModel), typeof(CodeLine),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    // Declared so that a theme change, which changes the text colour, redraws the line.
    public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(typeof(CodeLine),
        new FrameworkPropertyMetadata(Brushes.Black, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));

    public DiffLineViewModel? Line
    {
        get => (DiffLineViewModel?)GetValue(LineProperty);
        set => SetValue(LineProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var text = Format(Line?.Text ?? "");
        return new Size(text.WidthIncludingTrailingWhitespace, text.Height);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        if (Line is not { } line) return;

        if (line.Indent > GuideColumns && TryFindResource("Code.Guide") is Brush guide)
        {
            var column = Format(" ").WidthIncludingTrailingWhitespace;
            for (var i = GuideColumns; i < line.Indent; i += GuideColumns)
                drawingContext.DrawRectangle(guide, null, new Rect(Math.Round(i * column), 0, 1, ActualHeight));
        }

        var text = Format(line.Text);
        foreach (var token in line.Tokens)
            if (token.Kind != TokenKind.Plain && TryFindResource("Code." + token.Kind) is Brush brush)
                text.SetForegroundBrush(brush, token.Start, token.Length);
        drawingContext.DrawText(text, new Point(0, Math.Round((ActualHeight - text.Height) / 2)));
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new CodeLinePeer(this);

    private FormattedText Format(string text) => new(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
        new Typeface(TextElement.GetFontFamily(this), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), TextElement.GetFontSize(this),
        (Brush)GetValue(ForegroundProperty), null, TextOptions.GetTextFormattingMode(this), VisualTreeHelper.GetDpi(this).PixelsPerDip);

    /// <summary>Lets screen readers read the line.</summary>
    private sealed class CodeLinePeer(CodeLine owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override string GetNameCore() => owner.Line?.Text ?? "";

        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;
    }
}
