namespace VersionSidekick.Domain.Repositories;

/// <summary>A repository in the user's list, with what the user chose for it. Its status is always read from Git.</summary>
/// <param name="Path">Root folder.</param>
/// <param name="Group">Project or client, or null for none.</param>
public record RegisteredRepository(string Path, string? Group = null, bool IsFavourite = false, bool IsPinned = false);
