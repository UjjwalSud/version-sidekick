namespace VersionSidekick.Presentation.Settings;

/// <summary>The Settings document.</summary>
public partial class SettingsViewModel : DocumentViewModel
{
    private readonly IRepositoryService _repositories;
    private readonly IThemeService _theme;
    private readonly IExplorerMenu _explorerMenu;
    private string? _repository;

    public SettingsViewModel(RepositorySession session, IRepositoryService repositories, IThemeService theme, IExplorerMenu explorerMenu, ProviderInfo provider)
        : base(session, "Settings", "settings", canClose: true)
    {
        _repositories = repositories;
        _theme = theme;
        _explorerMenu = explorerMenu;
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

    /// <summary>Whether folders in Windows Explorer have an item that opens them in this app.</summary>
    public bool IsInExplorerMenu
    {
        get => _explorerMenu.IsOn;
        set
        {
            if (value == _explorerMenu.IsOn) return;
            if (!_explorerMenu.Set(value)) Session.Notify("Windows did not allow the change to the Explorer menu.");
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsNotInExplorerMenu));
        }
    }

    public bool IsNotInExplorerMenu
    {
        get => !IsInExplorerMenu;
        set => IsInExplorerMenu = !value;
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
