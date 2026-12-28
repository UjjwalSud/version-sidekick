using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace VersionSidekick.App.Converters;

/// <summary>Bold when the value is true.</summary>
public class BoldWhenConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is true ? FontWeights.Bold : FontWeights.Normal;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
