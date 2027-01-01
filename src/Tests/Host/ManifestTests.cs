using System.Text;

namespace VersionSidekick.Tests.Host;

public class ManifestTests
{
    [Fact]
    public void The_program_tells_windows_that_it_handles_the_scale_of_each_screen()
    {
        var program = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "VersionSidekick.App.exe"));
        Assert.True(program.AsSpan().IndexOf(Encoding.ASCII.GetBytes(">PerMonitorV2, PerMonitor</dpiAwareness>")) >= 0, "app.manifest is not part of the program.");
    }
}
