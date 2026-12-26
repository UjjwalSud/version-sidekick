namespace MyGit.Infrastructure.Common;

/// <summary>Shared by the live services: runs Git and turns failures into <see cref="GitException"/>.</summary>
public abstract class GitServiceBase(GitRunner runner)
{
    protected static readonly string[] DiffCommand = ["diff", "--no-color", "--no-ext-diff"];

    protected GitRunner Runner { get; } = runner;

    protected async Task<string> RunAsync(string repository, IEnumerable<string> arguments, string? input = null,
        IProgress<string>? progress = null, CancellationToken ct = default)
    {
        var result = await Runner.RunAsync(repository, arguments, input, progress, ct);
        return result.ExitCode == 0 ? result.Output : throw GitErrors.Create(result);
    }

    /// <summary>Passes file names through standard input, because long lists exceed the Windows command-line limit.</summary>
    protected async Task RunOnFilesAsync(string repository, string[] command, IReadOnlyList<FileChange> files, CancellationToken ct)
    {
        // With an empty list, Git would act on every file.
        if (files.Count == 0) return;
        await RunAsync(repository, [.. command, "--pathspec-from-file=-", "--pathspec-file-nul"],
            input: string.Join('\0', files.SelectMany(Paths)), ct: ct);
    }

    protected static string[] Paths(FileChange file) => file.OldPath is null ? [file.Path] : [file.OldPath, file.Path];

    protected static GitException Phase3() => new(GitErrorKind.Other, "This operation arrives with live Git integration in Phase 3.");
}
