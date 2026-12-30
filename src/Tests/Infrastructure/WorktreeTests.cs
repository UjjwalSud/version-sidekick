using System.Diagnostics;
using VersionSidekick.Infrastructure.Common;
using static VersionSidekick.Tests.Common.TempRepositories;

namespace VersionSidekick.Tests.Infrastructure;

public sealed class WorktreeTests : LiveServices
{
    [Fact]
    public async Task A_new_branch_opens_in_its_own_folder()
    {
        var (_, local, _) = await Temp.CreateWithRemoteAsync();
        await GitAsync(local, "config", "branch.autoSetupMerge", "always");
        var folder = Folder("local-feature");
        await Worktrees.AddNewBranchAsync(local, folder, "feature/ünï", await FindAsync(local, "origin/main"));

        var status = await Repositories.GetStatusAsync(folder);
        Assert.Equal(("feature/ünï", null, true, local), (status.Branch, status.Upstream, status.IsWorktree, status.Original));
        status = await Repositories.GetStatusAsync(local);
        Assert.Equal(("main", false, null), (status.Branch, status.IsWorktree, status.Original));
        Assert.Equal([folder, local, null], (await Branches.GetBranchesAsync(local)).Select(b => b.Folder));
        Assert.Equal(folder, await Repositories.OpenAsync(folder));

        // Git allows a branch in one folder only.
        var branch = await FindAsync(local, "feature/ünï");
        await FailsAsync(GitErrorKind.BranchInUse, () => Branches.SwitchBranchAsync(local, branch));
        await FailsAsync(GitErrorKind.BranchInUse, () => Branches.DeleteBranchAsync(local, branch, force: true));

        // From inside a worktree, into a folder that exists but is empty. It still belongs to the original.
        var second = Directory.CreateDirectory(Folder("second")).FullName;
        await Worktrees.AddNewBranchAsync(folder, second, "second", null);
        Assert.Equal(local, (await Repositories.GetStatusAsync(second)).Original);
    }

    [Fact]
    public async Task An_existing_branch_opens_in_its_own_folder()
    {
        var (_, local, other) = await Temp.CreateWithRemoteAsync();
        await GitAsync(other, "switch", "-c", "team/work");
        await CommitFileAsync(other, "work.txt", "w", "Work");
        await GitAsync(other, "push", "-u", "origin", "team/work");
        await Sync.FetchAsync(local);
        // A tag with the same name must not confuse Git.
        await GitAsync(local, "tag", "team/work", "main");

        var remote = await FindAsync(local, "origin/team/work");
        await Worktrees.AddAsync(local, Folder("one"), remote);
        var status = await Repositories.GetStatusAsync(Folder("one"));
        Assert.Equal(("team/work", "origin/team/work"), (status.Branch, status.Upstream));
        Assert.Equal("w", ReadFile(Folder("one"), "work.txt"));
        await Worktrees.RemoveAsync(local, Folder("one"));

        // Now there is a local branch of that name.
        await Worktrees.AddAsync(local, Folder("two"), remote);
        Assert.Equal("team/work", (await Repositories.GetStatusAsync(Folder("two"))).Branch);
        await FailsAsync(GitErrorKind.BranchInUse, () => Worktrees.AddAsync(local, Folder("three"), remote));
        await FailsAsync(GitErrorKind.BranchInUse, () => Branches.SwitchBranchAsync(local, remote));
        Assert.Equal(GitErrorKind.BranchInUse, GitErrors.Create(new GitResult(128, "", "fatal: 'team/work' is already checked out at 'C:/two'")).Kind);
        Assert.Contains(await Branches.GetBranchesAsync(local), b => b.Name == "team/work" && !b.IsRemote);
        await Worktrees.RemoveAsync(local, Folder("two"));
        await Worktrees.AddAsync(local, Folder("three"), await FindAsync(local, "team/work"));
        Assert.Equal("team/work", (await Repositories.GetStatusAsync(Folder("three"))).Branch);
    }

    [Fact]
    public async Task A_failed_create_leaves_no_branch_behind()
    {
        var (_, local, other) = await Temp.CreateWithRemoteAsync();
        await GitAsync(other, "push", "origin", "main:theirs");
        await Sync.FetchAsync(local);
        Write(Temp.Root, @"full\file.txt", "x");
        Write(Temp.Root, "file", "x");
        foreach (var folder in new[] { Folder("full"), Folder(@"file\inside") })
        {
            await FailsAsync(GitErrorKind.Other, () => Worktrees.AddNewBranchAsync(local, folder, "new", null));
            await FailsAsync(GitErrorKind.Other, async () => await Worktrees.AddAsync(local, folder, await FindAsync(local, "origin/theirs")));
        }

        // The files cannot be written.
        Write(local, @".git\info\attributes", "shared.txt filter=bad\n");
        await GitAsync(local, "config", "filter.bad.smudge", "false");
        await GitAsync(local, "config", "filter.bad.required", "true");
        await FailsAsync(GitErrorKind.Other, () => Worktrees.AddNewBranchAsync(local, Folder("new"), "new", null));
        Assert.False(Directory.Exists(Folder("new")));
        File.Delete(Path.Combine(local, @".git\info\attributes"));

        // A branch that was there before stays.
        await FailsAsync(GitErrorKind.Other, () => Worktrees.AddNewBranchAsync(local, Folder("new"), "bad name", null));
        await GitAsync(local, "branch", "mine");
        await FailsAsync(GitErrorKind.Other, () => Worktrees.AddNewBranchAsync(local, Folder("new"), "mine", null));
        Assert.Equal(["main", "mine"], (await Branches.GetBranchesAsync(local)).Where(b => !b.IsRemote).Select(b => b.Name));
    }

    [Fact]
    public async Task Only_an_empty_folder_outside_every_repository_can_be_used()
    {
        var (remote, local, _) = await Temp.CreateWithRemoteAsync();
        Directory.CreateDirectory(Folder("empty"));
        Write(Temp.Root, @"full\file.txt", "x");
        await CheckAsync(FolderProblem.None, Folder("empty"));
        await CheckAsync(FolderProblem.None, Folder("empty") + '\\');
        await CheckAsync(FolderProblem.None, Folder(@"new\one"));
        await CheckAsync(FolderProblem.NotEmpty, Folder("full"));
        await CheckAsync(FolderProblem.NotEmpty, local);
        await CheckAsync(FolderProblem.InsideRepository, Path.Combine(local, @"a\b"), local);
        await CheckAsync(FolderProblem.InsideRepository, Path.Combine(remote, "a"), remote);
        await CheckAsync(FolderProblem.InsideRepository, Path.Combine(local, @".git\a"), Path.Combine(local, ".git"));
        await Worktrees.AddNewBranchAsync(local, Folder("linked"), "linked", null);
        await CheckAsync(FolderProblem.InsideRepository, Folder(@"linked\a"), Folder("linked"));
        var noDrive = Enumerable.Range('D', 23).Select(d => $@"{(char)d}:\").First(d => !Directory.Exists(d));
        foreach (var bad in new[] { "", "new", @"\new", Folder(@"full\file.txt"), noDrive + "new", Folder("a\0b") }) await CheckAsync(FolderProblem.NotValid, bad);

        async Task CheckAsync(FolderProblem problem, string folder, string? repository = null) =>
            Assert.Equal(new FolderCheck(problem, repository), await Worktrees.CheckFolderAsync(folder));
    }

    [Fact]
    public async Task Removing_never_loses_work()
    {
        var (_, local, _) = await Temp.CreateWithRemoteAsync();
        await CommitFileAsync(local, ".gitignore", "ignored/\n", "Ignore");
        var folder = Folder("feature");
        await Worktrees.AddNewBranchAsync(local, folder, "feature", null);

        Write(folder, "new.txt", "x");
        await RefusesAsync(GitErrorKind.UncommittedChanges);
        File.Delete(Path.Combine(folder, "new.txt"));
        Write(folder, "shared.txt", "mine");
        await RefusesAsync(GitErrorKind.UncommittedChanges);
        await CommitFileAsync(folder, "shared.txt", "mine", "Mine");
        await GitAsync(folder, "switch", "--detach");
        await RefusesAsync(GitErrorKind.NoBranch);
        await GitAsync(folder, "switch", "feature");

        // In use: an open file, and a program that works in the folder.
        using (File.OpenRead(Path.Combine(folder, "shared.txt"))) await RefusesAsync(GitErrorKind.FolderInUse);
        Directory.CreateDirectory(Path.Combine(folder, "ignored"));
        using (var program = Process.Start(new ProcessStartInfo("cmd.exe", "/c pause") { WorkingDirectory = Path.Combine(folder, "ignored"), RedirectStandardInput = true, RedirectStandardOutput = true, CreateNoWindow = true })!)
        {
            await program.StandardOutput.ReadAsync(new char[1]);
            await RefusesAsync(GitErrorKind.FolderInUse);
            program.StandardInput.Close();
            await program.WaitForExitAsync();
        }

        // Ignored files go, also those with paths that are too long for older programs. The branch and its commit stay.
        Write(folder, Path.Combine("ignored", new string('x', 120), new string('y', 120), "file.txt"), "x");
        await Worktrees.RemoveAsync(local, folder);
        Assert.False(Directory.Exists(folder));
        var branch = await FindAsync(local, "feature");
        Assert.Null(branch.Folder);
        Assert.Equal("Mine", (await GitAsync(local, "log", "-1", "--format=%s", "feature")));
        await FailsAsync(GitErrorKind.FolderNotFound, () => Worktrees.RemoveAsync(local, folder));

        async Task RefusesAsync(GitErrorKind kind)
        {
            await FailsAsync(kind, () => Worktrees.CheckRemoveAsync(folder));
            await FailsAsync(kind, () => Worktrees.RemoveAsync(local, folder));
            Assert.True(File.Exists(Path.Combine(folder, "shared.txt")));
            Assert.Single(Directory.GetDirectories(Temp.Root, "feature*"));
        }
    }

    [Fact]
    public async Task A_worktree_of_a_bare_repository_has_no_original_to_open()
    {
        var (remote, _, _) = await Temp.CreateWithRemoteAsync();
        await Worktrees.AddNewBranchAsync(remote, Folder("work"), "work", null);
        var status = await Repositories.GetStatusAsync(Folder("work"));
        Assert.Equal((true, null), (status.IsWorktree, status.Original));

        // Git names the bare folder for main, but main can be switched to.
        var main = await FindAsync(Folder("work"), "main");
        Assert.Null(main.Folder);
        await Branches.SwitchBranchAsync(Folder("work"), main);
    }

    private string Folder(string name) => Path.Combine(Temp.Root, name);
}
