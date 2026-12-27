using VersionSidekick.Presentation.Shell;

namespace VersionSidekick.Tests.Presentation;

public class StartOptionsTests
{
    [Theory]
    [InlineData(null, false)]
    [InlineData(null, true, "--dummy")]
    [InlineData(@"D:\my work\shop", false, @"D:\my work\shop")]
    [InlineData(@"D:\shop", true, "--dummy", @"D:\shop")]
    [InlineData(@"D:\", false, "D:\"")] // What arrives when Explorer starts the app with "D:\".
    [InlineData(null, false, "")]
    public void Reads_the_folder_and_the_provider(string? folder, bool isDummy, params string[] args) =>
        Assert.Equal(new StartOptions(isDummy, folder), StartOptions.Parse(args));
}
