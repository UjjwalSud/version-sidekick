using System.Collections.ObjectModel;

namespace VersionSidekick.Presentation.Output;

/// <summary>The Git Output panel.</summary>
public partial class OutputViewModel(ISettingsStore settings) : ObservableObject
{
    private const double CollapsedHeight = 27;
    private const double DefaultHeight = 108;
    private const int MaxLines = 1000;

    public ObservableCollection<OutputLineViewModel> Lines { get; } = [];

    [ObservableProperty]
    public partial double Height { get; set; } = settings.Current.OutputHeight;

    public void Write(string text, OutputKind kind = OutputKind.Normal)
    {
        foreach (var line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            Lines.Add(new OutputLineViewModel($"{DateTime.Now:HH:mm:ss}  {line.TrimEnd()}", kind));
        while (Lines.Count > MaxLines) Lines.RemoveAt(0);
    }

    /// <summary>Adds an empty line, so that the next operation stands apart.</summary>
    public void EndGroup()
    {
        if (Lines.Count > 0 && Lines[^1].Text.Length > 0) Lines.Add(new OutputLineViewModel(""));
    }

    [RelayCommand]
    private void Clear() => Lines.Clear();

    [RelayCommand]
    private void Toggle() => Height = Height > CollapsedHeight ? CollapsedHeight : DefaultHeight;
}
