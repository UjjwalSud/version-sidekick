namespace VersionSidekick.Presentation.Diffs;

/// <summary>The comparison of one file.</summary>
public partial class DiffViewModel(RepositorySession session, DiffSettings settings) : ObservableObject
{
    private const int MaxLength = 5_000_000;
    private CancellationTokenSource? _loading;
    private (string?, string, string, string, string) _shown;

    public DiffSettings Settings { get; } = settings;

    [ObservableProperty] public partial DiffContent Content { get; private set; } = DiffContent.Empty;
    [ObservableProperty] public partial bool HasFile { get; private set; }
    [ObservableProperty] public partial bool IsLoading { get; private set; }
    [ObservableProperty] public partial string Name { get; private set; } = "";
    [ObservableProperty] public partial string Path { get; private set; } = "";
    [ObservableProperty] public partial string Description { get; private set; } = "";
    [ObservableProperty] public partial string Before { get; private set; } = "";
    [ObservableProperty] public partial string After { get; private set; } = "";

    /// <summary>Explorer and copy actions; null when the diff covers several files.</summary>
    [ObservableProperty] public partial PathViewModel? Location { get; private set; }

    public void Clear()
    {
        _loading?.Cancel();
        _shown = default;
        HasFile = false;
        IsLoading = false;
        Content = DiffContent.Empty;
    }

    public Task ShowFileAsync(FileChange file, string before, string after, Func<CancellationToken, Task<string>> load)
    {
        Location = session.CreatePath(file.Path);
        return ShowAsync(file.Path.Split('/')[^1], file.OldPath is null ? file.Path : $"{file.OldPath} → {file.Path}",
            $"{file.Kind} file", before, after, load, showFileNames: false);
    }

    /// <summary>Shows changes to several files as one diff.</summary>
    public Task ShowAllAsync(string name, string before, string after, Func<CancellationToken, Task<string>> load)
    {
        Location = null;
        return ShowAsync(name, "All files", "Several files", before, after, load, showFileNames: true);
    }

    /// <summary>Copies the code of the selected lines, without line numbers, markers, headings and padding.</summary>
    /// <param name="selected">The selected <see cref="DiffLineViewModel"/>s, in the order they are shown.</param>
    [RelayCommand]
    private void CopyLines(IReadOnlyList<object> selected)
    {
        var lines = selected.OfType<DiffLineViewModel>().Where(l => l.IsCode).Select(l => l.Source).ToList();
        if (lines.Count == 0) return;
        session.Shell.CopyText(string.Join(Environment.NewLine, lines));
        session.Notify(lines.Count == 1 ? "1 line copied" : $"{lines.Count} lines copied");
    }

    /// <summary>Cancels the previous load, so that a slow diff cannot replace a newer one.</summary>
    private async Task ShowAsync(string name, string path, string description, string before, string after,
        Func<CancellationToken, Task<string>> load, bool showFileNames)
    {
        _loading?.Cancel();
        var current = _loading = new CancellationTokenSource();
        (Name, Path, Description, Before, After) = (name, path, description, before, after);
        HasFile = true;
        IsLoading = true;
        try
        {
            var text = await load(current.Token);
            // Reloading the same comparison must not lose the user's place in it.
            var shown = (session.Repository, path, before, after, text);
            if (shown == _shown) return;
            if (text.Length > MaxLength) text = DiffParser.TooLarge;
            var content = await Task.Run(() => DiffParser.Parse(text, name, showFileNames), current.Token);
            if (current.IsCancellationRequested) return;
            Content = content;
            _shown = shown;
        }
        catch (OperationCanceledException)
        {
        }
        catch (GitException ex)
        {
            _shown = default;
            Content = DiffContent.Empty;
            session.ShowError(ex);
        }
        finally
        {
            if (_loading == current) IsLoading = false;
        }
    }
}
