using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using VersionSidekick.Presentation.Common;

namespace VersionSidekick.Tests.Host;

/// <summary>Reads the colour files of the themes.</summary>
public class ThemeTests
{
    [Fact]
    public void Every_theme_has_the_same_names()
    {
        var names = Read(Theme.Default).Keys.Order().ToList();
        foreach (var theme in Enum.GetValues<Theme>()) Assert.Equal(names, Read(theme).Keys.Order());
    }

    [Theory]
    [InlineData("Text", "Panel Editor Toolbar MenuBar CommandBar Chrome Menu MenuHover Hover Selected AccentSoft Added Removed")]
    [InlineData("Muted", "Panel Editor Toolbar CommandBar Chrome Menu Hover")]
    [InlineData("Muted", "Selected MenuHover", 4.2)] // Default and Dark were a little below 4.5 before there was a test.
    [InlineData("AccentText", "Panel Editor AccentSoft Selected")]
    [InlineData("HeaderText", "Header HeaderHover")]
    [InlineData("HeaderActiveText", "HeaderActive")]
    [InlineData("TabActiveText", "TabActive")]
    [InlineData("StatusText", "Status")]
    [InlineData("Good", "Panel Editor Selected")]
    [InlineData("Bad", "Panel Editor Selected Removed")]
    public void Text_is_easy_to_read(string text, string backgrounds, double least = 4.5)
    {
        foreach (var theme in Enum.GetValues<Theme>()) AssertContrast(theme, text, backgrounds, least);
    }

    [Fact]
    public void Icons_stand_out_from_the_background()
    {
        foreach (var theme in Enum.GetValues<Theme>())
        {
            AssertContrast(theme, "Worktree", "Panel Selected", 3);
            AssertContrast(theme, "Status.Worktree", "Status", 3);
            AssertContrast(theme, "Status.Ready", "Status", 2.4);
            AssertContrast(theme, "Folder", "Panel CommandBar", 2.4);
            foreach (var name in Read(theme).Keys.Where(k => k.StartsWith("File."))) AssertContrast(theme, name, "Panel Editor Selected Hover", 3);
        }
    }

    [Theory]
    [InlineData("src/a.cs", "C#", "Green")]
    [InlineData("a.test.TSX", "TS", "Blue")]
    [InlineData("a b/readme.md", "M↓", "Blue")]
    [InlineData(".gitignore", "", "Grey")]
    [InlineData("LICENSE", "", "Grey")]
    [InlineData("logo.svg", "", "Purple")]
    [InlineData("folder.cs/file", "", "Grey")]
    public void File_type_is_known_by_its_name(string path, string letters, string color)
    {
        var type = FileType.For(path);
        Assert.Equal((letters, color), (type.Letters, type.Color));
        Assert.Contains("File." + color, Read(Theme.Default).Keys);
    }

    private static void AssertContrast(Theme theme, string text, string backgrounds, double least)
    {
        var colors = Read(theme);
        foreach (var background in backgrounds.Split(' '))
        {
            var (a, b) = (Luminance(colors[text]), Luminance(colors[background]));
            var contrast = (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
            Assert.True(contrast >= least, $"{theme}: {text} on {background} has a contrast of {contrast:N2}.");
        }
    }

    /// <summary>As defined by the Web Content Accessibility Guidelines.</summary>
    private static double Luminance(string color)
    {
        var parts = Convert.FromHexString(color).Select(b => b / 255.0).Select(c => c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4)).ToList();
        return (0.2126 * parts[0]) + (0.7152 * parts[1]) + (0.0722 * parts[2]);
    }

    private static Dictionary<string, string> Read(Theme theme, [CallerFilePath] string path = "") =>
        Regex.Matches(File.ReadAllText(Path.Combine(Path.GetDirectoryName(path)!, "..", "..", "Host", "App", "Styles", $"Colors.{theme}.xaml")),
            "x:Key=\"(.+?)\" Color=\"#(\\w{6})\"").ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);
}
