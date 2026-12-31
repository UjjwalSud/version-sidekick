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
        Themes = [.. Enum.GetValues<Theme>().Select(t => new ThemeChoiceViewModel(t, this))];
        Theme = GetSaved(session.Settings.Current);
    }

    [ObservableProperty] public partial Theme Theme { get; set; }

    public IReadOnlyList<ThemeChoiceViewModel> Themes { get; }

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

    partial void OnThemeChanged(Theme value)
    {
        _theme.Apply(value);
        foreach (var choice in Themes) choice.Refresh();
        Session.Settings.Update(s => s with { Theme = value.ToString(), IsDark = value == Theme.Dark });
    }

    /// <summary>Settings from before there was a choice of themes only say whether the dark one is on.</summary>
    private static Theme GetSaved(AppSettings settings) =>
        settings.Theme is null ? settings.IsDark ? Theme.Dark : Theme.Default
        : Enum.TryParse<Theme>(settings.Theme, out var theme) && Enum.IsDefined(theme) ? theme : Theme.Default;
}
