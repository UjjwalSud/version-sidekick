namespace MyGit.Presentation.Diffs;

/// <summary>View options shared by every diff.</summary>
public partial class DiffSettings : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsUnified))]
    public partial bool IsSideBySide { get; set; } = true;

    public bool IsUnified
    {
        get => !IsSideBySide;
        set => IsSideBySide = !value;
    }
}
