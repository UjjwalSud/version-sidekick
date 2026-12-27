using System.Globalization;
using System.Windows.Data;

namespace VersionSidekick.App.Converters;

/// <summary>True if a width is smaller than the parameter, so that a row can leave out what does not fit.</summary>
public class IsNarrowConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        (double)value! < double.Parse((string)parameter!, CultureInfo.InvariantCulture);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
