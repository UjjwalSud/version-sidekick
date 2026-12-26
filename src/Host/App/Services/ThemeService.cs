using System.Windows;
using MyGit.Presentation.Common.Interfaces;

namespace MyGit.App.Services;

/// <summary>Swaps the colour dictionary, which is always the first one in App.xaml.</summary>
public class ThemeService : IThemeService
{
    public void Apply(bool dark) =>
        System.Windows.Application.Current.Resources.MergedDictionaries[0] = new ResourceDictionary
        {
            Source = new Uri($"/MyGit.App;component/Styles/Colors.{(dark ? "Dark" : "Light")}.xaml", UriKind.Relative),
        };
}
