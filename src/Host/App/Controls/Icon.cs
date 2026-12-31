using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace VersionSidekick.App.Controls;

/// <summary>Draws a line icon from Styles/Icons.xaml in the current text colour.</summary>
public class Icon : FrameworkElement
{
    private const double GridSize = 24;
    private const double Stroke = 1.65;

    public static readonly DependencyProperty KindProperty = DependencyProperty.Register(nameof(Kind), typeof(string), typeof(Icon),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(typeof(Icon),
        new FrameworkPropertyMetadata(Brushes.Black, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty IsFilledProperty = DependencyProperty.Register(nameof(IsFilled), typeof(bool), typeof(Icon),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Icon shown before the content of a button.</summary>
    public static readonly DependencyProperty BeforeProperty = DependencyProperty.RegisterAttached("Before", typeof(string), typeof(Icon));

    static Icon()
    {
        WidthProperty.OverrideMetadata(typeof(Icon), new FrameworkPropertyMetadata(15.0));
        HeightProperty.OverrideMetadata(typeof(Icon), new FrameworkPropertyMetadata(15.0));
        IsHitTestVisibleProperty.OverrideMetadata(typeof(Icon), new UIPropertyMetadata(false));
    }

    public string? Kind
    {
        get => (string?)GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    public bool IsFilled
    {
        get => (bool)GetValue(IsFilledProperty);
        set => SetValue(IsFilledProperty, value);
    }

    public Brush Foreground
    {
        get => (Brush)GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    public static string? GetBefore(DependencyObject element) => (string?)element.GetValue(BeforeProperty);

    public static void SetBefore(DependencyObject element, string? value) => element.SetValue(BeforeProperty, value);

    protected override void OnRender(DrawingContext drawingContext)
    {
        if (Kind is null || TryFindResource("Icon." + Kind) is not Geometry geometry) return;
        var pen = new Pen(Foreground, Stroke) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
        var scale = Math.Min(ActualWidth, ActualHeight) / GridSize;
        drawingContext.PushTransform(new MatrixTransform(scale, 0, 0, scale, (ActualWidth - (scale * GridSize)) / 2, (ActualHeight - (scale * GridSize)) / 2));
        drawingContext.DrawGeometry(IsFilled ? Foreground : null, pen, geometry);
        drawingContext.Pop();
    }
}
