namespace VersionSidekick.Presentation.Diffs;

/// <summary>View options shared by every diff.</summary>
public partial class DiffSettings(ISettingsStore settings) : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsUnified))]
    public partial bool IsSideBySide { get; set; } = settings.Current.IsSideBySide;

    public bool IsUnified
    {
        get => !IsSideBySide;
        set => IsSideBySide = !value;
    }

    partial void OnIsSideBySideChanged(bool value) => settings.Update(s => s with { IsSideBySide = value });
}
