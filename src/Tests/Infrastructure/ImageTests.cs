using static VersionSidekick.Tests.Common.TempRepositories;

namespace VersionSidekick.Tests.Infrastructure;

/// <summary>Images are compared as two pictures, so their exact bytes are needed.</summary>
public sealed class ImageTests : LiveServices
{
    [Fact]
    public async Task Changed_images_are_read_from_the_commit_the_index_and_the_disk()
    {
        var repo = await Temp.CreateAsync();
        Save(repo, "both ä.png", 1);
        Save(repo, "gone.png", 5);
        Save(repo, "old.png", 6);
        await CommitAsync(repo);
        Save(repo, "both ä.png", 2);
        await GitAsync(repo, "add", "--all");
        await GitAsync(repo, "mv", "old.png", "new.png");
        Save(repo, "both ä.png", 3);
        File.Delete(Path.Combine(repo, "gone.png"));
        Save(repo, "folder/added.png", 4);

        var status = await Repositories.GetStatusAsync(repo);
        await CheckAsync(status.Staged, true, "both ä.png", 1, 2);
        await CheckAsync(status.Staged, true, "new.png", 6, 6);
        await CheckAsync(status.Unstaged, false, "both ä.png", 2, 3);
        await CheckAsync(status.Unstaged, false, "gone.png", 5, null);
        await CheckAsync(status.Unstaged, false, "folder/added.png", null, 4);
        await GitAsync(repo, "add", "--all");
        status = await Repositories.GetStatusAsync(repo);
        await CheckAsync(status.Staged, true, "gone.png", 5, null);
        await CheckAsync(status.Staged, true, "folder/added.png", null, 4);

        async Task CheckAsync(IReadOnlyList<FileChange> files, bool staged, string path, int? before, int? after) =>
            Check(await Changes.GetImagesAsync(repo, files.Single(f => f.Path == path), staged), before, after);
    }

    [Fact]
    public async Task Images_of_a_commit_are_compared_with_its_parent()
    {
        var repo = await Temp.CreateAsync();
        Save(repo, "a.png", 1);
        Save(repo, "gone.png", 2);
        await CommitAsync(repo);
        await CheckAsync("a.png", null, 1);

        await GitAsync(repo, "mv", "a.png", "b.png");
        File.Delete(Path.Combine(repo, "gone.png"));
        Save(repo, "c.png", 3);
        await CommitAsync(repo);
        await CheckAsync("b.png", 1, 1);
        await CheckAsync("gone.png", 2, null);
        await CheckAsync("c.png", null, 3);

        async Task CheckAsync(string path, int? before, int? after)
        {
            var commit = (await History.GetCommitsAsync(repo, 0, 1))[0].Hash;
            var file = (await History.GetCommitFilesAsync(repo, commit)).Single(f => f.Path == path);
            Check(await History.GetCommitImagesAsync(repo, commit, file), before, after);
        }
    }

    [Fact]
    public async Task Conflicted_image_shows_both_sides()
    {
        var repo = await Temp.CreateAsync();
        Save(repo, "a.png", 1);
        Save(repo, "deleted.png", 1);
        await CommitAsync(repo);
        await GitAsync(repo, "switch", "-c", "topic");
        Save(repo, "a.png", 2);
        File.Delete(Path.Combine(repo, "deleted.png"));
        await CommitAsync(repo);
        await GitAsync(repo, "switch", "main");
        Save(repo, "a.png", 3);
        Save(repo, "deleted.png", 3);
        await CommitAsync(repo);
        await FailsAsync(GitErrorKind.Conflict, async () => await Branches.MergeAsync(repo, await FindAsync(repo, "topic")));

        var conflicted = (await Repositories.GetStatusAsync(repo)).Conflicted;
        Check(await Changes.GetImagesAsync(repo, conflicted.Single(f => f.Path == "a.png"), staged: false), 3, 2);
        Check(await Changes.GetImagesAsync(repo, conflicted.Single(f => f.Path == "deleted.png"), staged: false), 3, null);
    }

    [Fact]
    public async Task Image_that_cannot_be_read_gives_a_clear_error()
    {
        var repo = await Temp.CreateAsync();
        Save(repo, "a.png", 1);
        using var locked = new FileStream(Path.Combine(repo, "a.png"), FileMode.Open, FileAccess.Read, FileShare.None);
        await FailsAsync(GitErrorKind.Other, () => Changes.GetImagesAsync(repo, new FileChange("a.png", ChangeKind.Untracked), staged: false));
        await FailsAsync(GitErrorKind.Other, () => Changes.GetImagesAsync(repo, new FileChange("missing.png", ChangeKind.Modified), staged: true));
    }

    [Fact]
    public async Task Images_above_the_limit_are_not_read()
    {
        var repo = await Temp.CreateAsync();
        Save(repo, "a.png", 1);
        await CommitAsync(repo);
        var size = Image(1)!.Length;
        string[] command = ["cat-file", "--filters", "HEAD:a.png"];
        Assert.Equal(Image(1), (await Runner.RunForBytesAsync(repo, command, size)).Output);
        var (exitCode, output, _) = await Runner.RunForBytesAsync(repo, command, size - 1);
        Assert.Equal((0, null), (exitCode, output));

        // Only the length is set, which takes no time.
        using (var file = new FileStream(Path.Combine(repo, "a.png"), FileMode.Open)) file.SetLength(DiffLimits.MaxImage + 1L);
        var images = await Changes.GetImagesAsync(repo, new FileChange("a.png", ChangeKind.Modified), staged: false);
        Assert.Equal(Image(1), images.Before);
        Assert.Same(ImageVersions.TooLarge, images.After);
    }

    private static async Task CommitAsync(string repo)
    {
        await GitAsync(repo, "add", "--all");
        await GitAsync(repo, "commit", "-m", "Images");
    }

    private static void Save(string repo, string path, int version)
    {
        var file = Path.Combine(repo, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllBytes(file, Image(version)!);
    }

    /// <summary>Not a real image, but with the bytes that reading as text would change.</summary>
    private static byte[]? Image(int? version)
    {
        if (version is null) return null;
        var data = new byte[100_000];
        new Random(version.Value).NextBytes(data);
        return [0x89, 0, 13, 10, 10, 0xFF, 0xFE, .. data];
    }

    private static void Check(ImageVersions images, int? before, int? after)
    {
        Assert.Equal(Image(before), images.Before);
        Assert.Equal(Image(after), images.After);
    }
}
