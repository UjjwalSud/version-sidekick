using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace VersionSidekick.App.Converters;

/// <summary>Converts the bytes of an image file to a picture. Null if Windows cannot show it, or if it is too large.</summary>
public class PictureConverter : IValueConverter
{
    private const long MaxPixels = 40_000_000;

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not byte[] data) return null;
        try
        {
            using var stream = new MemoryStream(data);
            var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None);
            // An icon file holds several sizes.
            var frame = decoder.Frames.MaxBy(f => (f.PixelWidth, f.Format.BitsPerPixel));
            if (frame is null || (long)frame.PixelWidth * frame.PixelHeight > MaxPixels) return null;
            var picture = new CachedBitmap(frame, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            picture.Freeze();
            return picture;
        }
        catch (Exception)
        {
            // Damaged files fail in many ways, and none of them may close the app.
            return null;
        }
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
