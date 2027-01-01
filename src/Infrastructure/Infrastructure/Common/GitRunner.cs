using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace VersionSidekick.Infrastructure.Common;

/// <summary>
/// Runs git.exe without a console window or terminal prompts. Everything happens on a background thread,
/// because looking for a folder on a drive that is not connected can take many seconds.
/// </summary>
public class GitRunner
{
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);

    public async Task<GitResult> RunAsync(
        string workingDirectory,
        IReadOnlyCollection<string> arguments,
        string? input = null,
        IProgress<string>? progress = null,
        CancellationToken ct = default)
    {
        var (exitCode, output, error) = await RunAsync(workingDirectory, arguments, reader => reader.ReadToEndAsync(ct), input, progress, ct);
        return new GitResult(exitCode, output, error);
    }

    /// <summary>For output that is not text, such as an image.</summary>
    public Task<(int ExitCode, byte[] Output, string Error)> RunForBytesAsync(string workingDirectory, IReadOnlyCollection<string> arguments, CancellationToken ct = default) =>
        RunAsync(workingDirectory, arguments, async reader =>
        {
            using var bytes = new MemoryStream();
            await reader.BaseStream.CopyToAsync(bytes, ct);
            return bytes.ToArray();
        }, null, null, ct);

    private static Task<(int ExitCode, T Output, string Error)> RunAsync<T>(string workingDirectory, IReadOnlyCollection<string> arguments,
        Func<StreamReader, Task<T>> read, string? input, IProgress<string>? progress, CancellationToken ct) =>
        Task.Run(() => RunCoreAsync(workingDirectory, arguments, read, input, progress, ct), ct);

    private static async Task<(int ExitCode, T Output, string Error)> RunCoreAsync<T>(string workingDirectory, IReadOnlyCollection<string> arguments,
        Func<StreamReader, Task<T>> read, string? input, IProgress<string>? progress, CancellationToken ct)
    {
        // Windows reports a missing working directory with the same error as a missing git.exe.
        if (!Directory.Exists(workingDirectory))
            throw new GitException(GitErrorKind.FolderNotFound, $"The folder '{workingDirectory}' does not exist.");

        var startInfo = new ProcessStartInfo("git")
        {
            WorkingDirectory = workingDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = Utf8,
            StandardOutputEncoding = Utf8,
            StandardErrorEncoding = Utf8,
        };

        // Show non-English file names as they are, not as escape codes.
        startInfo.ArgumentList.Add("-c");
        startInfo.ArgumentList.Add("core.quotepath=false");
        // File names are always exact, never wildcard patterns. Commands without file names must not get this option:
        // it also reaches the user's hooks, and it stops "git stash" from removing the untracked files it has saved.
        if (arguments.Any(a => a == "--" || a.StartsWith("--pathspec-from-file", StringComparison.Ordinal)))
            startInfo.ArgumentList.Add("--literal-pathspecs");
        foreach (var argument in arguments)
            startInfo.ArgumentList.Add(argument);

        // Without a terminal, a prompt would hang. Credential Manager windows still work.
        startInfo.Environment["GIT_TERMINAL_PROMPT"] = "0";
        // Git would open a text editor for some messages. Accept its suggested text instead.
        startInfo.Environment["GIT_EDITOR"] = ":";
        startInfo.Environment["GIT_SEQUENCE_EDITOR"] = ":";
        // Background status checks must not take locks needed by the user's other Git tools.
        startInfo.Environment["GIT_OPTIONAL_LOCKS"] = "0";
        // Error classification relies on English messages.
        startInfo.Environment["LC_ALL"] = "C.UTF-8";

        using var process = new Process { StartInfo = startInfo };
        try
        {
            process.Start();
        }
        catch (Win32Exception ex)
        {
            throw new GitException(GitErrorKind.GitNotFound, $"Git could not be started. Is Git for Windows installed? ({ex.Message})");
        }

        try
        {
            var output = read(process.StandardOutput);
            var error = ReadErrorAsync(process.StandardError, progress, ct);
            await WriteInputAsync(process.StandardInput, input, ct);
            await Task.WhenAll(output, error, process.WaitForExitAsync(ct)).WaitAsync(ct);
            return (process.ExitCode, await output, await error);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw;
        }
    }

    private static async Task WriteInputAsync(StreamWriter writer, string? input, CancellationToken ct)
    {
        try
        {
            if (input is not null)
                await writer.WriteAsync(input.AsMemory(), ct);
            writer.Close();
        }
        catch (IOException)
        {
            // Git exited before reading its input; the exit code reports the real problem.
        }
    }

    /// <summary>Collects error output, reporting each line. Git ends progress updates with a carriage return.</summary>
    private static async Task<string> ReadErrorAsync(StreamReader reader, IProgress<string>? progress, CancellationToken ct)
    {
        var all = new StringBuilder();
        var line = new StringBuilder();
        var buffer = new char[1024];
        int count;
        while ((count = await reader.ReadAsync(buffer, ct)) > 0)
        {
            all.Append(buffer, 0, count);
            foreach (var c in buffer.AsSpan(0, count))
            {
                if (c is not ('\r' or '\n'))
                    line.Append(c);
                else if (line.Length > 0)
                {
                    progress?.Report(line.ToString().Trim());
                    line.Clear();
                }
            }
        }
        return all.ToString();
    }
}
