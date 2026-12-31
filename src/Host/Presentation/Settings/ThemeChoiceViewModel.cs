namespace VersionSidekick.Presentation.Settings;

/// <summary>One of the themes, as shown in Settings and in the menus.</summary>
public class ThemeChoiceViewModel(Theme theme, SettingsViewModel owner) : ObservableObject
{
    public string Title { get; } = theme.ToString();

    public bool IsChosen
    {
        get => owner.Theme == theme;
        set
        {
            if (value) owner.Theme = theme;
        }
    }

    public IRelayCommand ChooseCommand { get; } = new RelayCommand(() => owner.Theme = theme);

    public void Refresh() => OnPropertyChanged(nameof(IsChosen));
}
