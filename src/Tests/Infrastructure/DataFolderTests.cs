using System.Security.AccessControl;
using System.Security.Principal;
using VersionSidekick.Infrastructure.Common;

namespace VersionSidekick.Tests.Infrastructure;

public sealed class DataFolderTests : IDisposable
{
    private const string Fallback = @"C:\fallback";
    private readonly string _program = Directory.CreateTempSubdirectory("version-sidekick-tests-").FullName;

    private string Data => Path.Combine(_program, "Data");

    public void Dispose() => Directory.Delete(_program, recursive: true);

    [Fact]
    public void The_folder_is_created_next_to_the_program()
    {
        Assert.Equal(Data, DataFolder.Find(_program, Fallback));
        Assert.Empty(Directory.GetFileSystemEntries(Data));
    }

    [Fact]
    public void A_folder_that_cannot_be_written_to_is_not_used()
    {
        var folder = Directory.CreateDirectory(Data);
        var rule = new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.CreateFiles, AccessControlType.Deny);
        var access = folder.GetAccessControl();
        access.AddAccessRule(rule);
        folder.SetAccessControl(access);
        try
        {
            Assert.Equal(Fallback, DataFolder.Find(_program, Fallback));
        }
        finally
        {
            access.RemoveAccessRule(rule);
            folder.SetAccessControl(access);
        }
    }
}
