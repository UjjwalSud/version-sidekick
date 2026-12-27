namespace VersionSidekick.Presentation.Repositories;

/// <summary>A repository found in a folder, which the user can tick.</summary>
public partial class FoundRepositoryViewModel(string path) : ObservableObject
{
    public string Name { get; } = Path.GetFileName(path);

    public string FullPath { get; } = path;

    [ObservableProperty] public partial bool IsSelected { get; set; } = true;
}
