namespace VersionSidekick.Infrastructure.Dummy.Common;

/// <summary>Shared by the dummy services: delays, file updates and commits on the sample repositories.</summary>
public abstract class DummyServiceBase(SampleStore store)
{
    protected const string UserName = SampleRepositories.UserName;

    protected SampleStore Store { get; } = store;

    protected Task LocalAsync(CancellationToken ct) => Task.Delay(Store.SimulateDelays ? 150 : 0, ct);

    protected async Task NetworkAsync(SampleRepository? repo, string label, IProgress<string>? progress, CancellationToken ct)
    {
        for (var percent = 0; percent <= 100; percent += 20)
        {
            await Task.Delay(Store.SimulateDelays ? 300 : 0, ct);
            if (repo?.RemoteError is not null) throw repo.RemoteError;
            progress?.Report($"{label}: {percent}%");
        }
    }

    protected SampleRepository Find(string path) => Store.Find(path);

    protected static SampleBranch FindBranch(SampleRepository repo, Branch branch) =>
        (branch.IsRemote ? repo.Remotes : repo.Locals).Find(b => b.Name == branch.Name)
        ?? throw new GitException(GitErrorKind.Other, $"error: branch '{branch.Name}' not found");

    /// <summary>Starts from the current commit if <paramref name="start"/> is null.</summary>
    protected static SampleBranch AddBranch(SampleRepository repo, string name, Branch? start)
    {
        if (name.Length == 0 || name.Contains(' ')) throw new GitException(GitErrorKind.Other, $"fatal: '{name}' is not a valid branch name");
        if (repo.Locals.Exists(b => b.Name == name)) throw new GitException(GitErrorKind.Other, $"fatal: a branch named '{name}' already exists");
        var branch = new SampleBranch(name, (start is null ? repo.Current : FindBranch(repo, start)).Commits);
        repo.Locals.Add(branch);
        return branch;
    }

    /// <summary>The local branch of that name. For a remote branch, one that tracks it is added if there is none. Fails if another folder has it open.</summary>
    protected SampleBranch GetLocalBranch(SampleRepository repo, Branch branch)
    {
        var source = FindBranch(repo, branch);
        var name = branch.IsRemote ? BranchNameHelper.WithoutRemote(branch.Name) : branch.Name;
        var local = repo.Locals.Find(b => b.Name == name);
        if (local is null) repo.Locals.Add(local = new SampleBranch(name, source.Commits, branch.Name));
        if (local != repo.Current && Store.FindFolder(repo, local) is { } folder)
            throw new GitException(GitErrorKind.BranchInUse, $"fatal: '{name}' is already used by worktree at '{folder}'");
        return local;
    }

    /// <summary>Fast-forwards when possible, otherwise adds a merge commit.</summary>
    protected static void Merge(SampleRepository repo, SampleBranch source)
    {
        var missing = source.MissingFrom(repo.Current);
        if (missing.Count == 0) return;
        var hasOwnCommits = repo.Current.MissingFrom(source).Count > 0;
        repo.Current.Commits.InsertRange(0, missing);
        if (hasOwnCommits) AddCommit(repo, $"Merge branch '{source.Name}'", []);
    }

    protected static void AddCommit(SampleRepository repo, string message, IReadOnlyList<SampleFile> files)
    {
        var commits = repo.Current.Commits;
        var (subject, body) = StringHelper.SplitFirstLine(message);
        commits.Insert(0, SampleRepositories.Commit(subject, UserName, DateTimeOffset.Now, files,
            body, [.. commits.Take(1).Select(c => c.Info.Hash)]));
    }

    protected async Task UpdateFilesAsync(string repository, IReadOnlyList<FileChange> files, bool staged, Func<SampleFile, SampleFile?> update, CancellationToken ct)
    {
        await LocalAsync(ct);
        var repo = Find(repository);
        var paths = files.Select(f => f.Path).ToHashSet();
        var updated = repo.Files.Select(f => f.Staged == staged && paths.Contains(f.Change.Path) ? update(f) : f).OfType<SampleFile>().ToList();
        repo.Files.Clear();
        repo.Files.AddRange(updated);
    }

    protected static SampleFile Restage(SampleFile file, bool staged)
    {
        var kind = (file.Change.Kind, staged) switch
        {
            (ChangeKind.Untracked, true) => ChangeKind.Added,
            (ChangeKind.Added, false) => ChangeKind.Untracked,
            (ChangeKind.Conflicted, true) => ChangeKind.Modified,
            _ => file.Change.Kind,
        };
        return file with { Staged = staged, Change = file.Change with { Kind = kind } };
    }

    /// <summary>One entry per path; the latest wins.</summary>
    protected static List<SampleFile> Combine(IEnumerable<SampleFile> files) =>
        [.. files.GroupBy(f => f.Change.Path).Select(g => g.Last())];

    protected static IReadOnlyList<FileChange> Changes(IEnumerable<SampleFile> files) => [.. files.Select(f => f.Change)];

    protected static string Diff(IEnumerable<SampleFile> files, FileChange file) =>
        files.FirstOrDefault(f => f.Change.Path == file.Path)?.Diff ?? "";

    protected static ImageVersions Images(IEnumerable<SampleFile> files, FileChange file) =>
        files.FirstOrDefault(f => f.Change.Path == file.Path)?.Images ?? new ImageVersions(null, null);
}
