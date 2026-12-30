namespace VersionSidekick.Application.Changes;

/// <summary>Works with uncommitted changes. Failures raise <see cref="GitException"/>.</summary>
public interface IChangeService
{
    Task<string> GetFileDiffAsync(string repository, FileChange file, bool staged, CancellationToken ct = default);

    /// <summary>For a conflict, the two versions are those of the two sides.</summary>
    Task<ImageVersions> GetImagesAsync(string repository, FileChange file, bool staged, CancellationToken ct = default);
    Task StageAsync(string repository, IReadOnlyList<FileChange> files, CancellationToken ct = default);
    Task UnstageAsync(string repository, IReadOnlyList<FileChange> files, CancellationToken ct = default);
    Task DiscardAsync(string repository, IReadOnlyList<FileChange> files, CancellationToken ct = default);
    Task CommitAsync(string repository, string message, bool amend = false, CancellationToken ct = default);
}
