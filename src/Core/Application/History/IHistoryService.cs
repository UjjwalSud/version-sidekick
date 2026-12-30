namespace VersionSidekick.Application.History;

/// <summary>Reads commits. Failures raise <see cref="GitException"/>.</summary>
public interface IHistoryService
{
    Task<IReadOnlyList<Commit>> GetCommitsAsync(string repository, int skip, int take, CancellationToken ct = default);
    Task<IReadOnlyList<FileChange>> GetCommitFilesAsync(string repository, string commit, CancellationToken ct = default);
    Task<string> GetCommitFileDiffAsync(string repository, string commit, FileChange file, CancellationToken ct = default);
    Task<ImageVersions> GetCommitImagesAsync(string repository, string commit, FileChange file, CancellationToken ct = default);
}
