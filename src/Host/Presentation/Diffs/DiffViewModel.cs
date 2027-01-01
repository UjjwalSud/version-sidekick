using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace VersionSidekick.Presentation.Diffs;

/// <summary>The comparison of one file.</summary>
public partial class DiffViewModel(RepositorySession session, DiffSettings settings) : ObservableObject
{
    private CancellationTokenSource? _loading;
    private (string?, string, string, string, string) _shown;

    public DiffSettings Settings { get; } = settings;

    [ObservableProperty] public partial DiffContent Content { get; private set; } = DiffContent.Empty;
    [ObservableProperty] public partial DiffImage? BeforeImage { get; private set; }
    [ObservableProperty] public partial DiffImage? AfterImage { get; private set; }

    /// <summary>True if the file is shown as two pictures instead of as code.</summary>
    [ObservableProperty] public partial bool IsImage { get; private set; }

    [ObservableProperty] public partial bool HasFile { get; private set; }
    [ObservableProperty] public partial bool IsLoading { get; private set; }
    [ObservableProperty] public partial string Name { get; private set; } = "";
    [ObservableProperty] public partial string Path { get; private set; } = "";
    [ObservableProperty] public partial FileType? Type { get; private set; }
    [ObservableProperty] public partial string Description { get; private set; } = "";
    [ObservableProperty] public partial string Before { get; private set; } = "";
    [ObservableProperty] public partial string After { get; private set; } = "";

    /// <summary>Explorer and copy actions; null when the diff covers several files.</summary>
    [ObservableProperty] public partial PathViewModel? Location { get; private set; }

    public void Clear()
    {
        _loading?.Cancel();
        HasFile = false;
        IsLoading = false;
        SetContent(DiffContent.Empty);
    }

    /// <summary>Shows an image as two pictures, and any other file as code.</summary>
    public Task ShowFileAsync(FileChange file, string before, string after,
        Func<CancellationToken, Task<string>> load, Func<CancellationToken, Task<ImageVersions>> loadImages)
    {
        (Location, Type) = (session.CreatePath(file.Path), FileType.For(file.Path));
        return ShowAsync(file.Path.Split('/')[^1], file.OldPath is null ? file.Path : $"{file.OldPath} → {file.Path}",
            $"{file.Kind} file", before, after,
            DiffImage.IsImage(file.Path) ? ct => ShowImagesAsync(file, loadImages, ct) : ct => ShowCodeAsync(load, showFileNames: false, ct));
    }

    /// <summary>Shows changes to several files as one diff.</summary>
    public Task ShowAllAsync(string name, string before, string after, Func<CancellationToken, Task<string>> load)
    {
        (Location, Type) = (null, null);
        return ShowAsync(name, "All files", "Several files", before, after, ct => ShowCodeAsync(load, showFileNames: true, ct));
    }

    /// <summary>Copies the selected code, without line numbers, markers, headings and padding.</summary>
    [RelayCommand]
    private void Copy(CodeSelection selection)
    {
        if (selection.GetText() is not { } text) return;
        session.Shell.CopyText(text);
        session.Notify("Copied");
    }

    /// <summary>Cancels the previous load, so that a slow diff cannot replace a newer one.</summary>
    private async Task ShowAsync(string name, string path, string description, string before, string after,
        Func<CancellationToken, Task> show)
    {
        _loading?.Cancel();
        var current = _loading = new CancellationTokenSource();
        (Name, Path, Description, Before, After) = (name, path, description, before, after);
        HasFile = true;
        IsLoading = true;
        try
        {
            await show(current.Token);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            SetContent(DiffContent.Empty);
            session.ShowError($"Compare {path}", ex);
        }
        finally
        {
            if (_loading == current) IsLoading = false;
        }
    }

    private async Task ShowCodeAsync(Func<CancellationToken, Task<string>> load, bool showFileNames, CancellationToken ct)
    {
        var name = Name;
        var text = await load(ct);
        // A hash, because keeping the text would double the memory of a large comparison.
        var hash = await Task.Run(() => Hash(MemoryMarshal.AsBytes(text.AsSpan())), ct);
        if (ct.IsCancellationRequested || IsShown(hash, out var shown)) return;
        if (text.Length > DiffLimits.MaxText) text = DiffParser.TooLarge;
        var content = await Task.Run(() => DiffParser.Parse(text, name, showFileNames), ct);
        if (ct.IsCancellationRequested) return;
        SetContent(content);
        _shown = shown;
    }

    private async Task ShowImagesAsync(FileChange file, Func<CancellationToken, Task<ImageVersions>> load, CancellationToken ct)
    {
        var images = await load(ct);
        var hash = await Task.Run(() => $"{HashImage(images.Before)} {HashImage(images.After)}", ct);
        if (ct.IsCancellationRequested || IsShown(hash, out var shown)) return;
        var isConflict = file.Kind == ChangeKind.Conflicted;
        SetContent(DiffContent.Empty,
            new DiffImage(isConflict ? "Ours" : $"Before · {Before}", images.Before),
            new DiffImage(isConflict ? "Theirs" : $"After · {After}", images.After));
        _shown = shown;

        static string HashImage(byte[]? data) => data is null ? "" : Hash(data);
    }

    private static string Hash(ReadOnlySpan<byte> data) => Convert.ToHexString(SHA256.HashData(data));

    /// <summary>Reloading the same comparison must not lose the user's place in it.</summary>
    private bool IsShown(string content, out (string?, string, string, string, string) shown)
    {
        shown = (session.Repository, Path, Before, After, content);
        return shown == _shown;
    }

    /// <summary>Shows either code or two images.</summary>
    private void SetContent(DiffContent content, DiffImage? before = null, DiffImage? after = null)
    {
        _shown = default;
        (Content, BeforeImage, AfterImage, IsImage) = (content, before, after, before is not null);
    }
}
