namespace VersionSidekick.Presentation.History;

/// <summary>A commit as shown in a list.</summary>
public partial class CommitViewModel(Commit commit) : ObservableObject
{
    /// <summary>Whether the commit exists only on this computer, as of the last push or fetch.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Details), nameof(Label))]
    public partial bool IsUnpushed { get; set; }

    public string Hash => commit.Hash;

    public string ShortHash => commit.ShortHash;

    public string Subject => commit.Subject;

    public string Author => commit.AuthorName;

    /// <summary>For screen readers.</summary>
    public string Label => IsUnpushed ? $"{Subject}, not pushed yet" : Subject;

    /// <summary>In the user's own time zone and format.</summary>
    public string Date => commit.Date.LocalDateTime.ToString("g");

    public string Details => $"{commit.Subject}\n{commit.AuthorName}, {Date}\n{commit.Hash}{(IsUnpushed ? "\nNot pushed yet" : "")}{(commit.Body.Length > 0 ? "\n\n" + commit.Body : "")}";
}
