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

    /// <summary>A program that a hook left running can keep the output open. Git's own output is already there when Git ends.</summary>
    private static readonly TimeSpan OutputWait = TimeSpan.FromSeconds(2);

    /// <param name="maxLength">If the output is longer, in characters, Git is stopped and the rest is left out. Only for commands that change nothing.</param>
    public async Task<GitResult> RunAsync(
        string workingDirectory,
        IReadOnlyCollection<string> arguments,
        string? input = null,
        IProgress<string>? progress = null,
        int maxLength = int.MaxValue,
        CancellationToken ct = default)
    {
        var output = new TextOutput(maxLength);
        var (exitCode, error) = await RunAsync(workingDirectory, arguments, async reader =>
        {
            await output.ReadAsync(reader, ct);
            return !output.IsCutOff;
        }, input, progress, ct);
        return new GitResult(output.IsCutOff ? 0 : exitCode, output.ToString(), error);
    }

    /// <summary>For output that is not text, such as an image. The output is null if it has more than <paramref name="maxLength"/> bytes.</summary>
    public async Task<(int ExitCode, byte[]? Output, string Error)> RunForBytesAsync(string workingDirectory, IReadOnlyCollection<string> arguments, int maxLength, CancellationToken ct = default)
    {
        using var output = new MemoryStream();
        var isCutOff = false;
        var (exitCode, error) = await RunAsync(workingDirectory, arguments, async reader =>
        {
            var buffer = new byte[81_920];
            int count;
            while (!isCutOff && (count = await reader.BaseStream.ReadAsync(buffer, ct)) > 0)
            {
                lock (output) output.Write(buffer, 0, count);
                isCutOff = output.Length > maxLength;
            }
            return !isCutOff;
        }, null, null, ct);
        if (isCutOff) return (0, null, error);
        lock (output) return (exitCode, output.ToArray(), error);
    }

    /// <param name="read">Reads the output. Returns false if the rest is not wanted.</param>
    private static Task<(int ExitCode, string Error)> RunAsync(string workingDirectory, IReadOnlyCollection<string> arguments,
        Func<StreamReader, Task<bool>> read, string? input, IProgress<string>? progress, CancellationToken ct) =>
        Task.Run(() => RunCoreAsync(workingDirectory, arguments, read, input, progress, ct), ct);

    private static async Task<(int ExitCode, string Error)> RunCoreAsync(string workingDirectory, IReadOnlyCollection<string> arguments,
        Func<StreamReader, Task<bool>> read, string? input, IProgress<string>? progress, CancellationToken ct)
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
            var error = new TextOutput(progress: progress);
            var reading = Task.WhenAll(ReadOutputAsync(), error.ReadAsync(process.StandardError, ct));
            // The output can end later than Git, and then nobody waits for it.
            _ = reading.ContinueWith(t => t.Exception, CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);
            await WriteInputAsync(process.StandardInput, input, ct);
            await process.WaitForExitAsync(ct);
            await Task.WhenAny(reading, Task.Delay(OutputWait, ct));
            ct.ThrowIfCancellationRequested();
            if (reading.IsCompleted) await reading;
            return (process.ExitCode, error.ToString());
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw;
        }

        async Task ReadOutputAsync()
        {
            if (!await read(process.StandardOutput)) process.Kill(entireProcessTree: true);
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
}
