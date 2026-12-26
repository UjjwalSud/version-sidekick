namespace VersionSidekick.Presentation.Dialogs;

/// <summary>A confirmation or a request for one line of text.</summary>
public partial class DialogViewModel(string title, string message, string action, bool hasInput) : ObservableObject
{
    public string Title { get; } = title;

    public string Message { get; } = message;

    public string Action { get; } = action;

    public bool HasInput { get; } = hasInput;

    [ObservableProperty] public partial string Input { get; set; } = "";

    /// <summary>Becomes true when the user accepts, which closes the dialog.</summary>
    [ObservableProperty] public partial bool? Result { get; private set; }

    [RelayCommand]
    private void Accept() => Result = true;
}
