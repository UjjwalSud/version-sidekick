using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using VersionSidekick.Shared.Helpers;

namespace VersionSidekick.Tests.Architecture;

/// <summary>Fails the build when a layer depends on something it must not know about.</summary>
public class ArchitectureTests
{
    [Fact]
    public void Layers_reference_only_the_layers_below_them()
    {
        AssertReferences(typeof(StringHelper).Assembly);
        AssertReferences(typeof(FileChange).Assembly, "VersionSidekick.Shared");
        AssertReferences(typeof(IRepositoryService).Assembly, "VersionSidekick.Domain", "VersionSidekick.Shared");
        string[] core = ["VersionSidekick.Application", "VersionSidekick.Domain", "VersionSidekick.Shared"];
        AssertReferences(typeof(VersionSidekick.Infrastructure.Startup).Assembly, core);
        AssertReferences(typeof(VersionSidekick.Infrastructure.Dummy.Startup).Assembly, core);
        AssertReferences(typeof(VersionSidekick.Presentation.Startup).Assembly, core);
    }

    [Fact]
    public void Views_use_only_view_models()
    {
        foreach (var file in Directory.EnumerateFiles(Path.Combine(SourceFolder(), "Host", "App"), "*.xaml*", SearchOption.AllDirectories))
        {
            if (file.Contains(@"\obj\") || file.Contains(@"\bin\") || file.EndsWith("App.xaml.cs")) continue;
            var text = File.ReadAllText(file);
            Assert.False(Regex.IsMatch(text, @"VersionSidekick\.(Domain|Application|Infrastructure|Shared)\b"), $"{file} must use only ViewModels.");
            Assert.False(Regex.IsMatch(text, @"\b(Click|SelectionChanged|TextChanged|Loaded)="""), $"{file} must use commands and bindings, not event handlers.");
        }
    }

    private static void AssertReferences(Assembly assembly, params string[] allowed)
    {
        var references = assembly.GetReferencedAssemblies().Select(a => a.Name!).ToList();
        Assert.Empty(references.Where(n => n.StartsWith("VersionSidekick.")).Except(allowed));
        Assert.DoesNotContain(references, n => n is "PresentationFramework" or "PresentationCore" or "WindowsBase");
    }

    private static string SourceFolder([CallerFilePath] string path = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path)!, "..", ".."));
}
