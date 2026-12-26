namespace VersionSidekick.Domain.Stashes;

public record Stash(int Index, string Message, DateTimeOffset Date, string Hash = "");
