using System.Globalization;
using System.Windows;
using System.Windows.Media;
using VersionSidekick.Presentation.Common;

namespace VersionSidekick.App.Controls;

/// <summary>Draws the icon of a file type, in the colour that the theme has for it. Without a type it is the plain file icon.</summary>
public class FileIcon : Icon
{
    private const double FontSize = 11;
    private static readonly Typeface Letters = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);

    public static readonly DependencyProperty TypeProperty = DependencyProperty.Register(nameof(Type), typeof(FileType), typeof(FileIcon),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, (d, _) => ((FileIcon)d).Update()));

    static FileIcon() => WidthProperty.OverrideMetadata(typeof(FileIcon), new FrameworkPropertyMetadata(18.0));

    public FileIcon() => Update();

    public FileType? Type
    {
        get => (FileType?)GetValue(TypeProperty);
        set => SetValue(TypeProperty, value);
    }

    /// <summary>A reference, so that a theme change also changes the icon.</summary>
    private void Update()
    {
        Kind = Type?.Icon ?? "file";
        SetResourceReference(ForegroundProperty, "File." + (Type?.Color ?? "Grey"));
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        if (Type is not { Letters.Length: > 0 } type)
        {
            base.OnRender(drawingContext);
            return;
        }
        var text = new FormattedText(type.Letters, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Letters, FontSize, Foreground,
            VisualTreeHelper.GetDpi(this).PixelsPerDip);
        // Three letters are made narrower to fit.
        var scale = Math.Min(1, ActualWidth / text.Width);
        drawingContext.PushTransform(new TranslateTransform((ActualWidth - (text.Width * scale)) / 2, (ActualHeight - (text.Height * scale)) / 2));
        drawingContext.PushTransform(new ScaleTransform(scale, scale));
        drawingContext.DrawText(text, new Point());
        drawingContext.Pop();
        drawingContext.Pop();
    }
}
