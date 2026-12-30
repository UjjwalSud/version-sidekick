namespace VersionSidekick.Presentation.Explorer;

/// <summary>A row in the Repository Explorer.</summary>
public partial class TreeNodeViewModel(string title, string icon) : ObservableObject
{
    public string Title { get; } = title;

    [ObservableProperty] public partial string Icon { get; set; } = icon;

    public IReadOnlyList<TreeNodeViewModel> Children { get; init; } = [];

    public bool IsBold { get; init; }

    public bool IsMuted { get; init; }

    /// <summary>Highlights the current branch and the document being shown.</summary>
    [ObservableProperty] public partial bool IsActive { get; set; }

    [ObservableProperty] public partial bool IsSelected { get; set; }

    [ObservableProperty] public partial bool IsExpanded { get; set; } = true;

    /// <summary>Incoming and outgoing commits, or empty.</summary>
    [ObservableProperty] public partial string Track { get; set; } = "";

    /// <summary>Called when the user expands or collapses the node.</summary>
    public Action<bool>? ExpandedChanged { get; init; }

    /// <summary>The document this row opens, if any.</summary>
    public DocumentKind? Document { get; init; }

    /// <summary>Runs on a single click.</summary>
    public IRelayCommand? OpenCommand { get; init; }

    /// <summary>Runs on a double click or Enter.</summary>
    public IRelayCommand? ActivateCommand { get; init; }

    /// <summary>Set for branches.</summary>
    public BranchViewModel? Branch { get; init; }

    /// <summary>Set for repositories.</summary>
    public RepositoryViewModel? Repository { get; init; }

    /// <summary>Set for the user's folders.</summary>
    public FolderViewModel? Folder { get; init; }

    /// <summary>Whether the user can drag it to another place.</summary>
    public bool CanMove => Repository is not null || Folder is not null;

    partial void OnIsExpandedChanged(bool value) => ExpandedChanged?.Invoke(value);
}
