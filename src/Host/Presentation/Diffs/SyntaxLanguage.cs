namespace VersionSidekick.Presentation.Diffs;

/// <summary>What the highlighter needs to know about a file type.</summary>
public record SyntaxLanguage(string Keywords = "", string? LineComment = null, bool HasBlockComments = false, bool HasCode = true, bool HasTags = false)
{
    private const string CKeywords = "abstract as async await base bool break byte case catch char class const continue default delete do double else enum event explicit export extends extern false final finally float for foreach from function get goto if implements implicit import in init instanceof int interface internal is let lock long namespace new null object of operator out override package params partial private protected public readonly record ref required return sbyte sealed set short sizeof static string struct super switch this throw throws true try type typeof uint ulong undefined unsafe using var virtual void volatile when where while with yield";
    private const string PythonKeywords = "and as assert async await break class continue def del elif else except False finally for from global if import in is lambda None nonlocal not or pass raise return self True try while with yield";
    private const string SqlKeywords = "add all alter and as asc begin between by case cast check column commit constraint create cross declare default delete desc distinct drop else end exec exists foreign from full function go group having if in index inner insert into is join key left like merge not null on or order outer over primary procedure references return right rollback select set table then top transaction trigger union unique update values view when where with";
    private const string ShellKeywords = "case do done elif else esac exit fi for foreach function if in param return then try catch while true false null";

    private static readonly SyntaxLanguage None = new(HasCode: false);
    private static readonly SyntaxLanguage C = new(CKeywords, "//", HasBlockComments: true);
    private static readonly SyntaxLanguage Markup = new(HasCode: false, HasTags: true);
    private static readonly SyntaxLanguage Shell = new(ShellKeywords, "#");

    public HashSet<string> KeywordSet { get; } = new(Keywords.Split(' '), Keywords == SqlKeywords ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);

    public static SyntaxLanguage For(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".cs" or ".ts" or ".java" or ".c" or ".h" or ".cpp" or ".hpp" or ".go" or ".kt" or ".swift" or ".rs" or ".php" or ".dart" => C,
        ".js" or ".jsx" or ".tsx" or ".mjs" or ".cjs" => C with { HasTags = true },
        ".xml" or ".xaml" or ".html" or ".htm" or ".svg" or ".csproj" or ".props" or ".targets" or ".slnx" or ".config" or ".vue" or ".cshtml" or ".razor" => Markup,
        ".css" or ".scss" or ".less" => new SyntaxLanguage(HasBlockComments: true),
        ".json" => new SyntaxLanguage("true false null", "//", HasBlockComments: true),
        ".sql" => new SyntaxLanguage(SqlKeywords, "--", HasBlockComments: true),
        ".py" => new SyntaxLanguage(PythonKeywords, "#"),
        ".sh" or ".ps1" or ".psm1" or ".yml" or ".yaml" or ".toml" => Shell,
        _ => None,
    };
}
