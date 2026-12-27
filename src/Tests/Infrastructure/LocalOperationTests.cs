using VersionSidekick.Infrastructure.Branches;
using VersionSidekick.Infrastructure.Changes;
using VersionSidekick.Infrastructure.Common;
using VersionSidekick.Infrastructure.History;
using VersionSidekick.Infrastructure.Repositories;
using VersionSidekick.Infrastructure.Sync;
using static VersionSidekick.Tests.Common.TempRepositories;

namespace VersionSidekick.Tests.Infrastructure;

public sealed class LocalOperationTests : IDisposable
{
    private readonly TempRepositories _temp = new();
    private readonly RepositoryService _repositories = new(new GitRunner());
    private readonly ChangeService _changes = new(new GitRunner());
    private readonly HistoryService _history = new(new GitRunner());

    public void Dispose() => _temp.Dispose();

    [Fact]
    public async Task Open_returns_the_root_from_a_subfolder()
    {
        var repo = await _temp.CreateAsync("my répo 日本");
        Directory.CreateDirectory(Path.Combine(repo, "sub"));

        Assert.Equal(repo, await _repositories.OpenAsync(Path.Combine(repo, "sub")), ignoreCase: true);
    }

    [Theory]
    [InlineData("", GitErrorKind.NotARepository)]
    [InlineData("missing", GitErrorKind.FolderNotFound)]
    public async Task Open_reports_a_folder_that_is_not_a_repository(string folder, GitErrorKind kind)
    {
        var error = await Assert.ThrowsAsync<GitException>(() => _repositories.OpenAsync(Path.Combine(_temp.Root, folder)));
        Assert.Equal(kind, error.Kind);
    }

    [Fact]
    public async Task New_repository_has_a_branch_but_no_commits()
    {
        var repo = await _temp.CreateAsync();
        var status = await _repositories.GetStatusAsync(repo);

        Assert.Equal("main", status.Branch);
        Assert.Null(status.HeadCommit);
        Assert.Empty(await _history.GetCommitsAsync(repo, 0, 10));
    }

    [Theory]
    [InlineData("plain.txt")]
    [InlineData("folder/with space.txt")]
    [InlineData("naïve 日本語 файл.txt")]
    [InlineData("[ab].txt", "a.txt")]
    [InlineData("-dash.txt")]
    public async Task Stage_unstage_and_commit_a_file(string name, string? otherFile = null)
    {
        var repo = await _temp.CreateAsync();
        Write(repo, name, "héllo\n");
        if (otherFile is not null) Write(repo, otherFile, "must stay unstaged\n");
        var others = otherFile is null ? 0 : 1;

        var file = (await _repositories.GetStatusAsync(repo)).Unstaged.Single(f => f.Path == name);
        Assert.Equal(ChangeKind.Untracked, file.Kind);
        Assert.Contains("+héllo", await _changes.GetFileDiffAsync(repo, file, staged: false));

        await _changes.StageAsync(repo, [file]);
        var status = await _repositories.GetStatusAsync(repo);
        Assert.Equal(new FileChange(name, ChangeKind.Added), Assert.Single(status.Staged));
        Assert.Equal(others, status.Unstaged.Count);
        Assert.Contains("+héllo", await _changes.GetFileDiffAsync(repo, status.Staged[0], staged: true));

        // Also proves that unstaging works before the first commit.
        await _changes.UnstageAsync(repo, status.Staged);
        Assert.Empty((await _repositories.GetStatusAsync(repo)).Staged);

        await _changes.StageAsync(repo, [file]);
        await _changes.CommitAsync(repo, "Add ünïcode\n\n# not a comment\nSecond line");
        var commit = Assert.Single(await _history.GetCommitsAsync(repo, 0, 10));
        Assert.Equal("Add ünïcode", commit.Subject);
        Assert.Equal("# not a comment\nSecond line", commit.Body);
        Assert.Equal("Test User", commit.AuthorName);
    }

    [Fact]
    public async Task Rename_modify_and_delete_are_reported_and_a_rename_can_be_unstaged()
    {
        var repo = await _temp.CreateAsync();
        Write(repo, "gone.txt", "gone\n");
        Write(repo, "edit.txt", "old\n");
        await CommitFileAsync(repo, "before.txt", "same content\n", "First");
        await GitAsync(repo, "mv", "before.txt", "after.txt");
        File.Delete(Path.Combine(repo, "gone.txt"));
        Write(repo, "edit.txt", "new\n");

        var status = await _repositories.GetStatusAsync(repo);
        Assert.Equal(new FileChange("after.txt", ChangeKind.Renamed, "before.txt"), Assert.Single(status.Staged));
        Assert.Contains(new FileChange("gone.txt", ChangeKind.Deleted), status.Unstaged);
        var edited = new FileChange("edit.txt", ChangeKind.Modified);
        Assert.Contains(edited, status.Unstaged);
        Assert.Contains("-old\n+new", await _changes.GetFileDiffAsync(repo, edited, staged: false));
        Assert.Contains("rename from before.txt", await _changes.GetFileDiffAsync(repo, status.Staged[0], staged: true));

        await _changes.UnstageAsync(repo, status.Staged);
        Assert.Empty((await _repositories.GetStatusAsync(repo)).Staged);

        await _changes.StageAsync(repo, (await _repositories.GetStatusAsync(repo)).Unstaged);
        Assert.Empty((await _repositories.GetStatusAsync(repo)).Unstaged);
    }

    [Fact]
    public async Task Staging_an_empty_list_changes_nothing()
    {
        var repo = await _temp.CreateAsync();
        Write(repo, "a.txt", "a");
        await _changes.StageAsync(repo, []);
        Assert.Empty((await _repositories.GetStatusAsync(repo)).Staged);
    }

    [Fact]
    public async Task Commit_reports_when_there_is_nothing_to_commit()
    {
        var repo = await _temp.CreateAsync();
        await CommitFileAsync(repo, "a.txt", "a", "First");
        var error = await Assert.ThrowsAsync<GitException>(() => _changes.CommitAsync(repo, "Empty"));
        Assert.Equal(GitErrorKind.NothingToCommit, error.Kind);
    }

    [Fact]
    public async Task Commit_reports_a_locked_repository()
    {
        var repo = await _temp.CreateAsync();
        Write(repo, "a.txt", "a");
        File.WriteAllText(Path.Combine(repo, ".git", "index.lock"), "");
        var error = await Assert.ThrowsAsync<GitException>(() => _changes.StageAsync(repo, [new("a.txt", ChangeKind.Untracked)]));
        Assert.Equal(GitErrorKind.RepositoryLocked, error.Kind);
    }

    [Fact]
    public async Task Commit_reports_a_missing_identity()
    {
        var repo = await _temp.CreateAsync();
        await GitAsync(repo, "config", "user.name", "");
        await GitAsync(repo, "config", "user.email", "");
        await GitAsync(repo, "config", "user.useConfigOnly", "true");
        Write(repo, "a.txt", "a");
        await _changes.StageAsync(repo, [new("a.txt", ChangeKind.Untracked)]);
        var error = await Assert.ThrowsAsync<GitException>(() => _changes.CommitAsync(repo, "Message"));
        Assert.Equal(GitErrorKind.MissingIdentity, error.Kind);
    }

    [Fact]
    public async Task History_is_paged_newest_first()
    {
        var repo = await _temp.CreateAsync();
        foreach (var n in new[] { "1", "2", "3" }) await CommitFileAsync(repo, "a.txt", n, n);
        Assert.Equal(["2", "1"], (await _history.GetCommitsAsync(repo, 1, 5)).Select(c => c.Subject));
        Assert.Single((await _history.GetCommitsAsync(repo, 0, 1))[0].Parents);
    }

    [Fact]
    public async Task Unmerged_files_and_unmerged_branches_have_their_own_errors()
    {
        var repo = await _temp.CreateAsync();
        await CommitFileAsync(repo, "a.txt", "base\n", "Base");
        await GitAsync(repo, "switch", "-c", "feature");
        await CommitFileAsync(repo, "a.txt", "feature\n", "Feature");
        await GitAsync(repo, "switch", "main");
        await CommitFileAsync(repo, "a.txt", "main\n", "Main");
        var runner = new GitRunner();
        Assert.Equal(GitErrorKind.BranchNotMerged, GitErrors.Create(await runner.RunAsync(repo, ["branch", "-d", "feature"])).Kind);

        await runner.RunAsync(repo, ["merge", "feature"]);
        var error = await Assert.ThrowsAsync<GitException>(() => _changes.CommitAsync(repo, "Merge"));
        Assert.Equal(GitErrorKind.Conflict, error.Kind);
    }

    [Fact]
    public async Task Merge_conflict_and_detached_head_are_reported()
    {
        var repo = await _temp.CreateAsync();
        await CommitFileAsync(repo, "a.txt", "base\n", "Base");
        await GitAsync(repo, "switch", "-c", "feature");
        await CommitFileAsync(repo, "a.txt", "feature\n", "Feature");
        await GitAsync(repo, "switch", "main");
        await CommitFileAsync(repo, "a.txt", "main\n", "Main");
        await new GitRunner().RunAsync(repo, ["merge", "feature"]);

        var status = await _repositories.GetStatusAsync(repo);
        Assert.Equal(PausedOperation.Merge, status.Operation);
        Assert.Equal(new FileChange("a.txt", ChangeKind.Conflicted), Assert.Single(status.Conflicted));

        await GitAsync(repo, "merge", "--abort");
        await GitAsync(repo, "switch", "--detach");
        status = await _repositories.GetStatusAsync(repo);
        Assert.Null(status.Branch);
        Assert.Equal(PausedOperation.None, status.Operation);
    }
}
