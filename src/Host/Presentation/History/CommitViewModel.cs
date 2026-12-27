namespace VersionSidekick.Presentation.History;

/// <summary>A commit as shown in a list.</summary>
public class CommitViewModel(Commit commit)
{
    public string Hash => commit.Hash;

    public string ShortHash => commit.ShortHash;

    public string Subject => commit.Subject;

    public string Author => commit.AuthorName;

    /// <summary>In the user's own time zone and format.</summary>
    public string Date => commit.Date.LocalDateTime.ToString("g");

    public string Details => $"{commit.Subject}\n{commit.AuthorName}, {Date}\n{commit.Hash}{(commit.Body.Length > 0 ? "\n\n" + commit.Body : "")}";
}
