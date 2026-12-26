namespace MyGit.Presentation.Settings;

/// <summary>The Settings document.</summary>
public partial class SettingsViewModel(RepositorySession session, IRepositoryService repositories, IThemeService theme, ProviderInfo provider)
    : DocumentViewModel(session, "Settings", "settings", canClose: true)
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLight))]
    public partial bool IsDark { get; set; }

    public bool IsLight
    {
        get => !IsDark;
        set => IsDark = !value;
    }

    public string Provider { get; } = provider.Name;

    [ObservableProperty] public partial string GitVersion { get; private set; } = "";
    [ObservableProperty] public partial string Identity { get; private set; } = "";

    public override async Task LoadAsync(RepositoryStatus status)
    {
        GitVersion = await repositories.GetVersionAsync();
        try
        {
            var identity = await repositories.GetIdentityAsync(Repository);
            Identity = identity.Name is null ? "Not set" : $"{identity.Name} <{identity.Email}>";
        }
        catch (GitException ex)
        {
            Identity = ErrorText.For(ex);
        }
    }

    [RelayCommand]
    private void ToggleTheme() => IsDark = !IsDark;

    partial void OnIsDarkChanged(bool value) => theme.Apply(value);
}
