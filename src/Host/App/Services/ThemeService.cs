using System.Windows;
using VersionSidekick.Presentation.Common;
using VersionSidekick.Presentation.Common.Interfaces;

namespace VersionSidekick.App.Services;

/// <summary>Swaps the colour dictionary, which is always the first one in App.xaml.</summary>
public class ThemeService : IThemeService
{
    public void Apply(Theme theme) =>
        System.Windows.Application.Current.Resources.MergedDictionaries[0] = new ResourceDictionary
        {
            Source = new Uri($"/VersionSidekick.App;component/Styles/Colors.{theme}.xaml", UriKind.Relative),
        };
}
