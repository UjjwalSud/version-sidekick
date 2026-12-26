namespace VersionSidekick.Domain.History;

public record Commit(
    string Hash,
    string ShortHash,
    IReadOnlyList<string> Parents,
    string AuthorName,
    string AuthorEmail,
    DateTimeOffset Date,
    string Subject,
    string Body);
