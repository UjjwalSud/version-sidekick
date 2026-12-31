namespace VersionSidekick.Presentation.Common;

/// <summary>How the icon of a file looks: a few letters, or the name of a drawn icon.</summary>
/// <param name="Color">A named colour of the themes, without the start "File.".</param>
public record FileType(string Letters, string Color, string Icon = "file")
{
    private static readonly FileType Plain = new("", "Grey");
    private static readonly FileType Image = new("", "Purple", "image");
    private static readonly FileType Project = new("</>", "Purple");
    private static readonly FileType Markup = new("</>", "Blue");
    private static readonly FileType Style = new("#", "Blue");
    private static readonly FileType Script = new(">_", "Grey");
    private static readonly FileType Options = new("", "Grey", "settings");

    public static FileType For(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".cs" or ".csx" => new("C#", "Green"),
        ".ts" or ".tsx" or ".mts" or ".cts" => new("TS", "Blue"),
        ".js" or ".jsx" or ".mjs" or ".cjs" => new("JS", "Yellow"),
        ".json" or ".jsonc" => new("{ }", "Yellow"),
        ".md" => new("M↓", "Blue"),
        ".html" or ".htm" or ".cshtml" or ".razor" => new("</>", "Orange"),
        ".vue" => new("V", "Green"),
        ".xml" or ".xaml" or ".resx" => Markup,
        ".csproj" or ".vbproj" or ".fsproj" or ".sln" or ".slnx" or ".props" or ".targets" => Project,
        ".css" or ".scss" or ".less" => Style,
        ".sql" => new("SQL", "Orange"),
        ".py" => new("PY", "Blue"),
        ".java" => new("J", "Red"),
        ".kt" => new("KT", "Purple"),
        ".c" => new("C", "Blue"),
        ".h" or ".hpp" => new("H", "Purple"),
        ".cpp" => new("C++", "Blue"),
        ".go" => new("GO", "Blue"),
        ".rs" => new("RS", "Orange"),
        ".php" => new("PHP", "Purple"),
        ".swift" => new("SW", "Orange"),
        ".dart" => new("DT", "Blue"),
        ".rb" => new("RB", "Red"),
        ".ps1" or ".psm1" or ".sh" or ".bat" or ".cmd" => Script,
        ".yml" or ".yaml" or ".toml" or ".ini" or ".config" or ".editorconfig" or ".gitignore" or ".gitattributes" or ".env" => Options,
        ".pdf" => new("PDF", "Red"),
        ".svg" => Image,
        _ => DiffImage.IsImage(path) ? Image : Plain,
    };
}
