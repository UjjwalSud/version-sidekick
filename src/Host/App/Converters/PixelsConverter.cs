using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace VersionSidekick.App.Converters;

/// <summary>Converts between a number and a grid row height.</summary>
public class PixelsConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => new GridLength((double)value!);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => ((GridLength)value!).Value;
}
