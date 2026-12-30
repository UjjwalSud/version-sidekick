using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace VersionSidekick.App.Controls;

/// <summary>Drawn over a list while a row is dragged: a faint copy of the row at the mouse, and a line where it will land.</summary>
public class DragPreview : Adorner
{
    private const double LineThickness = 2, Margins = 4, Padding = 5, PictureOpacity = 0.75;
    private readonly ImageSource _picture;
    private readonly Vector _grip;
    private Point _mouse;
    private double? _line;

    /// <param name="list">The list that the row belongs to.</param>
    /// <param name="row">What to copy.</param>
    /// <param name="start">Where the row was pressed, so that it stays under the mouse at that place.</param>
    public DragPreview(UIElement list, FrameworkElement row, Point start) : base(list)
    {
        IsHitTestVisible = false;
        _picture = Copy(row);
        _grip = start - row.TranslatePoint(new Point(), list);
        // The empty part of a row, to the right of its name, is not copied.
        _grip.X = Math.Min(_grip.X, _picture.Width);
    }

    /// <summary>Whether the row can be dropped here.</summary>
    public bool HasLine => _line is not null;

    /// <param name="mouse">Relative to the list, as is <paramref name="line"/>.</param>
    /// <param name="line">Distance of the line from the top, or null for none.</param>
    public void Update(Point mouse, double? line)
    {
        (_mouse, _line) = (mouse, line);
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        var size = AdornedElement.RenderSize;
        if (_line is { } line && size.Width > 2 * Margins && size.Height > LineThickness)
        {
            var top = Math.Clamp(line - (LineThickness / 2), 0, size.Height - LineThickness);
            drawingContext.DrawRectangle((Brush)FindResource("AccentText"), null, new Rect(Margins, top, size.Width - (2 * Margins), LineThickness));
        }
        var picture = new Rect(_mouse - _grip, new Size(_picture.Width, _picture.Height));
        drawingContext.PushOpacity(PictureOpacity);
        drawingContext.DrawRoundedRectangle((Brush)FindResource("Selected"), new Pen((Brush)FindResource("Line"), 1), Rect.Inflate(picture, Padding, 0), 2, 2);
        drawingContext.DrawImage(_picture, picture);
        drawingContext.Pop();
    }

    /// <summary>A picture, because the row itself can be replaced by a refresh while it is dragged.</summary>
    private static RenderTargetBitmap Copy(FrameworkElement row)
    {
        var dpi = VisualTreeHelper.GetDpi(row);
        var area = new Rect(0, 0, Math.Max(1, Math.Min(row.DesiredSize.Width, row.ActualWidth)), Math.Max(1, row.ActualHeight));
        // A brush sees the row at its place in its parent.
        var source = Rect.Offset(area, VisualTreeHelper.GetOffset(row));
        var copy = new DrawingVisual();
        using (var context = copy.RenderOpen())
            context.DrawRectangle(new VisualBrush(row) { Viewbox = source, ViewboxUnits = BrushMappingMode.Absolute }, null, area);
        var picture = new RenderTargetBitmap((int)Math.Ceiling(area.Width * dpi.DpiScaleX), (int)Math.Ceiling(area.Height * dpi.DpiScaleY),
            dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
        picture.Render(copy);
        return picture;
    }
}
