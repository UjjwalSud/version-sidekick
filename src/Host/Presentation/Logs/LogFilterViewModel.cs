namespace VersionSidekick.Presentation.Logs;

/// <summary>One of the severities to show in the application logs, or all of them.</summary>
public class LogFilterViewModel(string title, LogLevel? level, LogsViewModel owner) : ObservableObject
{
    public string Title { get; } = title;

    public LogLevel? Level { get; } = level;

    public bool IsChosen
    {
        get => owner.Filter == this;
        set
        {
            if (value) owner.Filter = this;
        }
    }

    public void Refresh() => OnPropertyChanged(nameof(IsChosen));
}
