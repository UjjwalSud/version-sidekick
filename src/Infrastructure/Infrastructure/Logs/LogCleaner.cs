using System.Text;
using System.Text.RegularExpressions;

namespace VersionSidekick.Infrastructure.Logs;

/// <summary>
/// Prepares text for the log: removes passwords, tokens and the user's own folder, and limits the length.
/// When in doubt it removes too much. No pattern can know every secret, so Git's output is not recorded completely either.
/// </summary>
public static partial class LogCleaner
{
    public const int MaxMessage = 4_000;
    public const int MaxStackTrace = 16_000;
    private const string Removed = "***";
    private const int MaxDepth = 10;
    private static readonly Regex? UserFolder = CreateUserFolder(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));

    public static string Clean(string text, int maxLength)
    {
        text = PrivateKey().Replace(text, Removed);
        text = UserInfo().Replace(text, "://");
        text = Query().Replace(text, $"$1?{Removed}");
        text = Header().Replace(text, $"$1{Removed}");
        text = NamedValue().Replace(text, $"$1{Removed}");
        text = Option().Replace(text, $"$1{Removed}");
        text = Token().Replace(text, Removed);
        text = UserFolder?.Replace(text, "%USERPROFILE%") ?? text;
        // Shortened last, because half a token would not be recognised.
        return text.Length <= maxLength ? text : text[..(maxLength - 1)] + "…";
    }

    /// <summary>The message of the exception, and of those inside it.</summary>
    public static string GetMessage(Exception error)
    {
        var text = new StringBuilder(Describe(error));
        foreach (var inner in GetInner(error)) text.Append($"\n---> {inner.GetType().FullName}: {Describe(inner)}");
        return Clean(text.ToString(), MaxMessage);
    }

    /// <summary>The stack trace of the exception, and of those inside it. Null if it was never thrown.</summary>
    public static string? GetStackTrace(Exception error)
    {
        var text = new StringBuilder(error.StackTrace);
        foreach (var inner in GetInner(error).Where(e => e.StackTrace is not null)) text.Append($"\n---> {inner.GetType().FullName}\n{inner.StackTrace}");
        return text.Length == 0 ? null : Clean(text.ToString(), MaxStackTrace);
    }

    private static string Describe(Exception error) => error switch
    {
        // Git's output can contain what hooks and servers print, so only Git's own error lines are kept.
        GitException { IsGitOutput: true } git => string.Join('\n', [git.Kind.ToString(), .. git.Message.Split('\n')
            .Where(l => l.StartsWith("fatal:", StringComparison.Ordinal) || l.StartsWith("error:", StringComparison.Ordinal)).Select(l => l.TrimEnd())]),
        GitException git => $"{git.Kind}\n{git.Message}",
        // Its own message repeats the messages inside it.
        AggregateException several => $"{several.InnerExceptions.Count} errors",
        _ => error.Message,
    };

    private static IEnumerable<Exception> GetInner(Exception error, int depth = 1)
    {
        if (depth > MaxDepth) return [];
        IEnumerable<Exception> inner = error is AggregateException several ? several.InnerExceptions : error.InnerException is { } one ? [one] : [];
        return inner.SelectMany(e => GetInner(e, depth + 1).Prepend(e));
    }

    private static Regex? CreateUserFolder(string folder) => folder.Length == 0 ? null
        : new Regex(Regex.Escape(folder).Replace(@"\\", @"[\\/]+") + @"(?![\w-])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    [GeneratedRegex(@"-----BEGIN[^-]*PRIVATE KEY[\s\S]*?(?:-----END[^\r\n]*|\z)")]
    private static partial Regex PrivateKey();

    /// <summary>As in https://user:password@host.</summary>
    [GeneratedRegex(@"://[^\s'""]*@")]
    private static partial Regex UserInfo();

    /// <summary>As in https://host/path?token=abc.</summary>
    [GeneratedRegex(@"(://[^\s'""?]*)\?[^\s'""]*")]
    private static partial Regex Query();

    /// <summary>As in "Authorization: Basic abc", and the same without the name of the header.</summary>
    [GeneratedRegex(@"(authorization[""']?\s*[:=]\s*)[^\r\n]+|\bbearer\s+\S+|\bbasic\s+(?-i:(?=[a-z]*[A-Z0-9+/=]))[\w+/=-]{6,}", RegexOptions.IgnoreCase)]
    private static partial Regex Header();

    /// <summary>As in "password: abc" and "API_KEY=abc". Everything up to the end of the line is removed, because a password may contain spaces.</summary>
    [GeneratedRegex(@"((?:password|passwd|passphrase|pwd|token|secret|credential|cookie|api[_-]?key|access[_-]?key|private[_-]?key)[\w-]*[""']?\s*[:=]\s*)[^\r\n]+", RegexOptions.IgnoreCase)]
    private static partial Regex NamedValue();

    /// <summary>As in "--password abc".</summary>
    [GeneratedRegex(@"(--?[\w-]*(?:password|passphrase|token|secret|api-?key)[\w-]*\s+)\S+", RegexOptions.IgnoreCase)]
    private static partial Regex Option();

    /// <summary>
    /// GitHub, GitLab, AWS, Slack, npm and web tokens by their form, and any very long run of letters and digits, as Azure DevOps uses.
    /// A commit hash has only 40 characters from 0 to f, and stays.
    /// </summary>
    [GeneratedRegex(@"gh[pousr]_[\w.-]{16,}|github_pat_\w{16,}|\bgl[a-z]{1,8}-[\w.-]{16,}|\b(?:AKIA|ASIA)[0-9A-Z]{16}\b|\bxox[a-z]-[\w-]{10,}|\bnpm_\w{20,}"
        + @"|\beyJ[\w-]{8,}\.[\w.-]+|(?<![A-Za-z0-9+/])(?=[a-zA-Z/+]*[0-9])(?=[^A-Z]{0,39}[A-Z])(?=[0-9a-f]*[g-zA-Z/+])[A-Za-z0-9+/]{40}(?![A-Za-z0-9+/])"
        + @"|\b(?=[A-Za-z]*[0-9])[A-Za-z0-9]{50,}\b")]
    private static partial Regex Token();
}
