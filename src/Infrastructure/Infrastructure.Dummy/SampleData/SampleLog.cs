namespace VersionSidekick.Infrastructure.Dummy.SampleData;

/// <summary>Entries for the application log, of every level and on several days.</summary>
public static class SampleLog
{
    private const string Version = "Sample";

    /// <summary>Oldest first.</summary>
    public static IReadOnlyList<LogEntry> Create()
    {
        var now = DateTimeOffset.Now;
        return
        [
            Start(now.AddDays(-3)),
            new(now.AddDays(-3).AddMinutes(4), LogLevel.Warning, $"git push [{SampleRepositories.DefaultPath}]", typeof(GitException).FullName,
                "PushRejected\nerror: failed to push some refs", null, Version),
            Start(now.AddDays(-1)),
            new(now.AddDays(-1).AddMinutes(1), LogLevel.Error, $"git fetch in {SampleRepositories.Folder}failing-remote", typeof(GitException).FullName,
                "Network\nfatal: unable to access 'https://example.com/failing-remote.git/': Could not resolve host: example.com", null, Version),
            Start(now.AddSeconds(-4)),
            new(now.AddSeconds(-3), LogLevel.Warning, "Copy to the clipboard", "System.Runtime.InteropServices.COMException",
                "Another program is using the clipboard.", "   at VersionSidekick.App.Services.ShellService.CopyText(String text)", Version),
            new(now.AddSeconds(-2), LogLevel.Error, $"Read {SampleRepositories.Folder}moved-away", typeof(DirectoryNotFoundException).FullName,
                $"Could not find a part of the path '{SampleRepositories.Folder}moved-away'.\n---> System.IO.IOException: The device is not ready.",
                "   at VersionSidekick.Samples.FolderReader.Read(String path)\n   at VersionSidekick.Samples.FolderReader.ReadAll()\n---> System.IO.IOException\n   at VersionSidekick.Samples.Drive.Open()", Version),
        ];

        static LogEntry Start(DateTimeOffset time) => new(time, LogLevel.Information, "Start", null, "VersionSidekick on sample data", null, Version);
    }
}
