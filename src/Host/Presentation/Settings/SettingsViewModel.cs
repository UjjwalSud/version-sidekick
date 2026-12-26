namespace VersionSidekick.Presentation.Settings;

/// <summary>The Settings document.</summary>
public partial class SettingsViewModel : DocumentViewModel
{
    private readonly IRepositoryService _repositories;
    private readonly IThemeService _theme;
    private string? _repository;

    public SettingsViewModel(RepositorySession session, IRepositoryService repositories, IThemeService theme, ProviderInfo provider)
        : base(session, "Settings", "settings", canClose: true)
    {
        _repositories = repositories;
        _theme = theme;
        Provider = provider.Name;
        IsDark = session.Settings.Current.IsDark;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLight))]
    public partial bool IsDark { get; set; }

    public bool IsLight
    {
        get => !IsDark;
        set => IsDark = !value;
    }

    public string Provider { get; }

    public string Editor => Session.Settings.Current.Editor ?? "Default (Visual Studio Code, or Notepad)";

    [ObservableProperty] public partial string GitVersion { get; private set; } = "";
    [ObservableProperty] public partial string Identity { get; private set; } = "";

    public override async Task LoadAsync(RepositoryStatus status)
    {
        if (_repository == Repository) return;
        GitVersion = await _repositories.GetVersionAsync();
        var identity = await _repositories.GetIdentityAsync(Repository);
        Identity = identity.Name is null ? "Not set" : $"{identity.Name} <{identity.Email}>";
        _repository = Repository;
    }

    [RelayCommand]
    private void ToggleTheme() => IsDark = !IsDark;

    [RelayCommand]
    private void ChooseEditor()
    {
        if (Session.Dialogs.PickProgram("Choose an editor") is { } program) SetEditor(program);
    }

    [RelayCommand]
    private void ResetEditor() => SetEditor(null);

    private void SetEditor(string? program)
    {
        Session.Settings.Update(s => s with { Editor = program });
        OnPropertyChanged(nameof(Editor));
    }

    partial void OnIsDarkChanged(bool value)
    {
        _theme.Apply(value);
        Session.Settings.Update(s => s with { IsDark = value });
    }
}
