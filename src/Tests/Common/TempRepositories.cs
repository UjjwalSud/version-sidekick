using MyGit.Infrastructure.Common;
using System.Runtime.CompilerServices;

namespace MyGit.Tests.Common;

/// <summary>Creates throwaway repositories and deletes them afterwards.</summary>
public sealed class TempRepositories : IDisposable
{
    private static readonly GitRunner Runner = new();

    public string Root { get; } = Directory.CreateTempSubdirectory("mygit-tests-").FullName;

    /// <summary>Keeps the user's Git configuration, credentials and prompts out of every test.</summary>
    [ModuleInitializer]
    internal static void IsolateGit()
    {
        var config = Path.Combine(Path.GetTempPath(), $"mygit-tests-{Environment.ProcessId}.gitconfig");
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
        await GitAsync(Root, "init", name);
        return Path.Combine(Root, name);
    }

    /// <summary>Creates a bare remote with one commit, and two clones of it.</summary>
    public async Task<(string Remote, string Local, string Other)> CreateWithRemoteAsync()
    {
        var local = await CreateAsync("local");
        await CommitFileAsync(local, "shared.txt", "one\n", "First");
        await GitAsync(Root, "clone", "--bare", "local", "remote.git");
        var remote = Path.Combine(Root, "remote.git");
        await GitAsync(local, "remote", "add", "origin", remote);
        await GitAsync(local, "fetch");
        await GitAsync(local, "branch", "--set-upstream-to=origin/main");
        await GitAsync(Root, "clone", "remote.git", "other");
        return (remote, local, Path.Combine(Root, "other"));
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

    public void Dispose()
    {
        // Git marks its object files read-only, which blocks deletion on Windows.
        foreach (var file in Directory.EnumerateFiles(Root, "*", SearchOption.AllDirectories))
            File.SetAttributes(file, FileAttributes.Normal);
        Directory.Delete(Root, recursive: true);
    }
}
