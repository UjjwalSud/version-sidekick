using VersionSidekick.Infrastructure.Common;
using System.Runtime.CompilerServices;

namespace VersionSidekick.Tests.Common;

/// <summary>Creates throwaway repositories and deletes them afterwards.</summary>
public sealed class TempRepositories : IDisposable
{
    private static readonly GitRunner Runner = new();

    /// <summary>Starting Git is slow on Windows, so the sample repositories are created once and copied for each test.</summary>
    private static readonly Lazy<Task<string>> Samples = new(CreateSamplesAsync);

    public string Root { get; } = Directory.CreateTempSubdirectory("version-sidekick-tests-").FullName;

    /// <summary>Keeps the user's Git configuration, credentials and prompts out of every test.</summary>
    [ModuleInitializer]
    internal static void IsolateGit()
    {
        // The test host can be stopped before it has cleaned up, so remove what older runs left behind.
        foreach (var folder in Directory.GetDirectories(Path.GetTempPath(), "version-sidekick-tests-*").Where(f => Directory.GetCreationTimeUtc(f) < DateTime.UtcNow.AddHours(-1)))
        {
            try
            {
                Directory.Delete(folder, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Another test run is already removing it, or it holds read-only files.
            }
        }

        var config = Path.Combine(Path.GetTempPath(), $"version-sidekick-tests-{Environment.ProcessId}.gitconfig");
        File.WriteAllText(config, "[user]\n\tname = Test User\n\temail = test@example.com\n[init]\n\tdefaultBranch = main\n[core]\n\tautocrlf = false\n");
        AppDomain.CurrentDomain.ProcessExit += (_, _) => File.Delete(config);

        Environment.SetEnvironmentVariable("GIT_CONFIG_GLOBAL", config);
        Environment.SetEnvironmentVariable("GIT_CONFIG_NOSYSTEM", "1");
        Environment.SetEnvironmentVariable("GIT_ASKPASS", null);
        Environment.SetEnvironmentVariable("SSH_ASKPASS", null);
    }

    public static async Task<string> GitAsync(string directory, params string[] arguments)
    {
        var result = await Runner.RunAsync(directory, arguments);
        Assert.True(result.ExitCode == 0, $"git {string.Join(' ', arguments)}: {result.Error}");
        return result.Output.Trim();
    }

    public async Task<string> CreateAsync(string name = "repo")
    {
        var target = Path.Combine(Root, name);
        Copy(Path.Combine(await Samples.Value, "empty"), target);
        return target;
    }

    /// <summary>Creates a bare remote with one commit, and two clones of it.</summary>
    public async Task<(string Remote, string Local, string Other)> CreateWithRemoteAsync()
    {
        var samples = await Samples.Value;
        foreach (var name in new[] { "remote.git", "local", "other" })
            Copy(Path.Combine(samples, name), Path.Combine(Root, name));
        return (Path.Combine(Root, "remote.git"), Path.Combine(Root, "local"), Path.Combine(Root, "other"));
    }

    private static async Task<string> CreateSamplesAsync()
    {
        var root = Directory.CreateTempSubdirectory("version-sidekick-tests-").FullName;
        AppDomain.CurrentDomain.ProcessExit += (_, _) => Delete(root);
        await GitAsync(root, "init", "--template=", "empty");
        var local = Path.Combine(root, "local");
        Copy(Path.Combine(root, "empty"), local);
        await CommitFileAsync(local, "shared.txt", "one\n", "First");
        await GitAsync(root, "clone", "--template=", "--bare", "local", "remote.git");
        // A relative address still points to the right remote after copying.
        await GitAsync(local, "remote", "add", "origin", "../remote.git");
        await GitAsync(local, "fetch");
        await GitAsync(local, "branch", "--set-upstream-to=origin/main");
        await GitAsync(root, "clone", "--template=", "remote.git", "other");
        await GitAsync(Path.Combine(root, "other"), "remote", "set-url", "origin", "../remote.git");
        return root;
    }

    private static void Copy(string source, string target)
    {
        Directory.CreateDirectory(target);
        foreach (var folder in Directory.EnumerateDirectories(source, "*", SearchOption.AllDirectories))
            Directory.CreateDirectory(Path.Combine(target, Path.GetRelativePath(source, folder)));
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
            File.Copy(file, Path.Combine(target, Path.GetRelativePath(source, file)));
    }

    public static async Task CommitFileAsync(string repository, string file, string content, string message)
    {
        Write(repository, file, content);
        await GitAsync(repository, "add", "--all");
        await GitAsync(repository, "commit", "-m", message);
    }

    public static void Write(string repository, string file, string content)
    {
        var path = Path.Combine(repository, file);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }

    public void Dispose() => Delete(Root);

    private static void Delete(string root)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                // Git marks its object files read-only, which blocks deletion on Windows.
                foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
                    File.SetAttributes(file, FileAttributes.Normal);
                Directory.Delete(root, recursive: true);
                return;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException && attempt < 20)
            {
                // A screen may still be loading a comparison in the background.
                Thread.Sleep(250);
            }
        }
    }
}
