namespace VersionSidekick.Application.Repositories;

/// <summary>Opens, creates and describes repositories. Failures raise <see cref="GitException"/>.</summary>
public interface IRepositoryService
{
    Task<string> OpenAsync(string path, CancellationToken ct = default);

    /// <summary>Clones into <paramref name="directory"/>, which becomes the repository root.</summary>
    Task CloneAsync(string url, string directory, IProgress<string>? progress = null, CancellationToken ct = default);
    Task InitAsync(string directory, CancellationToken ct = default);

    /// <summary>Root folders of the repositories inside <paramref name="folder"/>. Reports the folder being searched.</summary>
    Task<IReadOnlyList<string>> FindRepositoriesAsync(string folder, IProgress<string>? progress = null, CancellationToken ct = default);
    Task<string> GetVersionAsync(CancellationToken ct = default);
    Task<GitIdentity> GetIdentityAsync(string repository, CancellationToken ct = default);
    Task<RepositoryStatus> GetStatusAsync(string repository, CancellationToken ct = default);
}
