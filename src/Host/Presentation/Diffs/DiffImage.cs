namespace VersionSidekick.Presentation.Diffs;

/// <summary>One side of an image comparison. The data is null where the file does not exist.</summary>
public record DiffImage(string Title, byte[]? Data)
{
    private static readonly string[] Extensions = [".png", ".jpg", ".jpeg", ".gif", ".bmp", ".ico", ".tif", ".tiff", ".webp"];

    public string Size { get; } = Data is null ? "" : $"{Data.Length / 1024.0:N1} KB";

    public static bool IsImage(string path) => Extensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);
}
