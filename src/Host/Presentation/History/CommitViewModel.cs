namespace VersionSidekick.Presentation.History;

/// <summary>A commit as shown in a list.</summary>
public class CommitViewModel(Commit commit)
{
    public string Hash => commit.Hash;

    public string ShortHash => commit.ShortHash;

    public string Subject => commit.Subject;

    public string Author => commit.AuthorName;

    public string Details => $"{commit.Subject}\n{commit.AuthorName}, {commit.Date.LocalDateTime:g}\n{commit.Hash}{(commit.Body.Length > 0 ? "\n\n" + commit.Body : "")}";
}
