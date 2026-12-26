using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace VersionSidekick.App.Converters;

/// <summary>Visible for true, a non-zero number, text or an object. The parameter "Not" reverses it.</summary>
public class VisibleWhenConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var visible = value is not (null or false or 0 or "");
        return visible != (parameter is "Not") ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
