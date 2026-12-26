using System.Collections.ObjectModel;

namespace VersionSidekick.Presentation.Output;

/// <summary>The Git Output panel.</summary>
public partial class OutputViewModel(ISettingsStore settings) : ObservableObject
{
    private const double CollapsedHeight = 27;
    private const double DefaultHeight = 108;
    private const int MaxLines = 1000;

    public ObservableCollection<string> Lines { get; } = [];

    [ObservableProperty]
    public partial double Height { get; set; } = settings.Current.OutputHeight;

    public void Write(string text)
    {
        foreach (var line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            Lines.Add($"{DateTime.Now:HH:mm:ss}  {line.TrimEnd()}");
        while (Lines.Count > MaxLines) Lines.RemoveAt(0);
    }

    [RelayCommand]
    private void Clear() => Lines.Clear();

    [RelayCommand]
    private void Toggle() => Height = Height > CollapsedHeight ? CollapsedHeight : DefaultHeight;
}
