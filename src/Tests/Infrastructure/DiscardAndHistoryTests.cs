using static VersionSidekick.Tests.Common.TempRepositories;

namespace VersionSidekick.Tests.Infrastructure;

public sealed class DiscardAndHistoryTests : LiveServices
{
    [Fact]
    public async Task Discard_restores_or_deletes_only_the_chosen_files()
    {
        var repo = await Temp.CreateAsync();
        Write(repo, "gone.txt", "gone\n");
        Write(repo, "keep.txt", "old\n");
        await CommitFileAsync(repo, "édit [1].txt", "old\n", "First");
        Write(repo, "édit [1].txt", "staged\n");
        await GitAsync(repo, "add", "--all");
        Write(repo, "édit [1].txt", "unstaged\n");
        Write(repo, "keep.txt", "mine\n");
        Write(repo, "new/a b.txt", "x");
        Write(repo, "new/other.txt", "x");
        File.Delete(Path.Combine(repo, "gone.txt"));

        var unstaged = (await Repositories.GetStatusAsync(repo)).Unstaged;
        await Changes.DiscardAsync(repo, [.. unstaged.Where(f => f.Path is not ("keep.txt" or "new/other.txt"))]);

        Assert.Equal("staged\n", ReadFile(repo, "édit [1].txt"));
        Assert.Equal("gone\n", ReadFile(repo, "gone.txt"));
        Assert.Equal("mine\n", ReadFile(repo, "keep.txt"));
        Assert.False(File.Exists(Path.Combine(repo, "new", "a b.txt")));
        Assert.True(File.Exists(Path.Combine(repo, "new", "other.txt")));
        await Changes.DiscardAsync(repo, []);
        Assert.Equal("mine\n", ReadFile(repo, "keep.txt"));
    }

    [Fact]
    public async Task Discard_never_deletes_a_repository_inside_the_repository()
    {
        var repo = await Temp.CreateAsync();
        await CommitFileAsync(repo, "a.txt", "a", "First");
        await GitAsync(repo, "init", "inner");
        await CommitFileAsync(Path.Combine(repo, "inner"), "b.txt", "b", "Inner");
        Write(repo, "a.txt", "changed");
        Write(repo, "a new file.txt", "new");
        await FailsAsync(GitErrorKind.Other, async () => await Changes.DiscardAsync(repo, (await Repositories.GetStatusAsync(repo)).Unstaged));
        Assert.True(File.Exists(Path.Combine(repo, "inner", "b.txt")));
        // Nothing else was discarded by halves.
        Assert.Equal("changed", ReadFile(repo, "a.txt"));
        Assert.True(File.Exists(Path.Combine(repo, "a new file.txt")));
    }

    [Fact]
    public async Task Many_new_files_with_long_names_can_be_discarded_at_once()
    {
        var repo = await Temp.CreateAsync();
        await CommitFileAsync(repo, "a.txt", "a", "First");
        // Together the names are far longer than a Windows command line.
        for (var i = 0; i < 600; i++) Write(repo, $"new files/{new string('x', 90)} {i}.txt", "x");
        Write(repo, "keep.txt", "x");
        var files = (await Repositories.GetStatusAsync(repo)).Unstaged;
        await Changes.DiscardAsync(repo, [.. files.Where(f => f.Path != "keep.txt")]);
        Assert.Equal("keep.txt", Assert.Single((await Repositories.GetStatusAsync(repo)).Unstaged).Path);
    }

    [Fact]
    public async Task Amend_replaces_the_last_commit()
    {
        var repo = await Temp.CreateAsync();
        await CommitFileAsync(repo, "a.txt", "a", "First");
        await CommitFileAsync(repo, "b.txt", "b", "Secnd");
        Write(repo, "c.txt", "c");
        await GitAsync(repo, "add", "--all");
        await Changes.CommitAsync(repo, "Second", amend: true);
        var commits = await History.GetCommitsAsync(repo, 0, 10);
        Assert.Equal(["Second", "First"], commits.Select(c => c.Subject));
        Assert.Equal(["b.txt", "c.txt"], (await History.GetCommitFilesAsync(repo, commits[0].Hash)).Select(f => f.Path));
    }

    [Fact]
    public async Task Failing_commit_hook_stops_the_commit_and_shows_its_message()
    {
        var repo = await Temp.CreateAsync();
        Write(repo, ".git/hooks/pre-commit", "#!/bin/sh\necho 'Tests must pass' >&2\nexit 1\n");
        Write(repo, "a.txt", "a");
        await GitAsync(repo, "add", "--all");
        var error = await Assert.ThrowsAsync<GitException>(() => Changes.CommitAsync(repo, "Blocked"));
        Assert.Contains("Tests must pass", error.Message);
        Assert.Empty(await History.GetCommitsAsync(repo, 0, 1));
    }

    [Fact]
    public async Task Long_paths_work_when_git_allows_them()
    {
        var repo = await Temp.CreateAsync();
        await GitAsync(repo, "config", "core.longpaths", "true");
        var file = $"{new string('a', 120)}/{new string('b', 120)}/{new string('c', 60)}.txt";
        await CommitFileAsync(repo, file, "old\n", "Long");
        Write(repo, file, "new\n");
        var change = Assert.Single((await Repositories.GetStatusAsync(repo)).Unstaged);
        Assert.Contains("+new", await Changes.GetFileDiffAsync(repo, change, staged: false));
        await Changes.StageAsync(repo, [change]);
        await Changes.UnstageAsync(repo, [change]);
        await Changes.DiscardAsync(repo, [change]);
        Assert.Equal("old\n", ReadFile(repo, file));
    }

    [Fact]
    public async Task Hooks_can_use_file_patterns()
    {
        var repo = await Temp.CreateAsync();
        Write(repo, ".git/hooks/pre-commit", "#!/bin/sh\ntest -n \"$(git diff --cached --name-only -- '*.txt')\"\n");
        Write(repo, "a.txt", "a");
        await GitAsync(repo, "add", "--all");
        await Changes.CommitAsync(repo, "Checked by a hook");
        Assert.Single(await History.GetCommitsAsync(repo, 0, 5));
    }

    [Fact]
    public async Task Commit_files_and_diffs_cover_first_renamed_binary_and_merge_commits()
    {
        var repo = await Temp.CreateAsync();
        // The user's own diff settings must not change what VersionSidekick reads.
        await GitAsync(repo, "config", "diff.noprefix", "true");
        await GitAsync(repo, "config", "color.ui", "always");
        await CommitFileAsync(repo, "one.txt", "line 1\nline 2\nline 3\nline 4\n", "Root");
        var root = (await History.GetCommitsAsync(repo, 0, 1))[0].Hash;
        Assert.Equal(new FileChange("one.txt", ChangeKind.Added), Assert.Single(await History.GetCommitFilesAsync(repo, root)));

        await GitAsync(repo, "mv", "one.txt", "two.txt");
        File.WriteAllBytes(Path.Combine(repo, "image.bin"), [0, 1, 2, 0]);
        await CommitFileAsync(repo, "two.txt", "line 1\nline 2\nline 3\nfour\n", "Rename");
        var rename = (await History.GetCommitsAsync(repo, 0, 1))[0].Hash;
        var files = await History.GetCommitFilesAsync(repo, rename);
        Assert.Contains(new FileChange("two.txt", ChangeKind.Renamed, "one.txt"), files);
        var diff = await History.GetCommitFileDiffAsync(repo, rename, files.Single(f => f.Path == "two.txt"));
        Assert.Contains("+++ b/two.txt", diff);
        Assert.Contains("-line 4\n+four", diff);
        Assert.Contains("Binary files", await History.GetCommitFileDiffAsync(repo, rename, files.Single(f => f.Path == "image.bin")));

        await GitAsync(repo, "switch", "-c", "side");
        await CommitFileAsync(repo, "side.txt", "side\n", "Side");
        await GitAsync(repo, "switch", "main");
        await CommitFileAsync(repo, "main.txt", "main\n", "Main");
        await GitAsync(repo, "merge", "--no-edit", "side");
        var merge = (await History.GetCommitsAsync(repo, 0, 1))[0];
        Assert.Equal(2, merge.Parents.Count);
        var merged = Assert.Single(await History.GetCommitFilesAsync(repo, merge.Hash));
        Assert.Equal("side.txt", merged.Path);
        Assert.Contains("+side", await History.GetCommitFileDiffAsync(repo, merge.Hash, merged));
    }
}
