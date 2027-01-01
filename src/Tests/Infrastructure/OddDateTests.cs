using VersionSidekick.Infrastructure.Common;
using static VersionSidekick.Tests.Common.TempRepositories;

namespace VersionSidekick.Tests.Infrastructure;

/// <summary>Old tools have written commits with dates that do not exist. Git accepts them, so the app must too.</summary>
public sealed class OddDateTests : LiveServices
{
    private static readonly DateTimeOffset Date = DateTimeOffset.FromUnixTimeSeconds(1_700_000_000);

    [Theory]
    [InlineData("+51800")]
    [InlineData("+1500")]
    [InlineData("-9999")]
    public async Task Commits_and_stashes_with_an_impossible_time_zone_are_read(string zone)
    {
        var repo = await Temp.CreateAsync();
        await CommitFileAsync(repo, "a.txt", "a", "First");
        var tree = await GitAsync(repo, "rev-parse", "HEAD^{tree}");
        var parent = $"parent {await GitAsync(repo, "rev-parse", "HEAD")}\n";
        // A stash is a commit with two parents.
        await GitAsync(repo, "stash", "store", "--message", "Odd stash", await CreateAsync(parent + parent));
        await GitAsync(repo, "update-ref", "HEAD", await CreateAsync(parent));

        var commits = await History.GetCommitsAsync(repo, 0, 10);
        Assert.Equal(["Odd", "First"], commits.Select(c => c.Subject));
        Assert.Equal((Date, "Body"), (commits[0].Date, commits[0].Body));
        var stash = Assert.Single(await Stashes.GetStashesAsync(repo));
        Assert.Equal((Date, "Odd stash"), (stash.Date, stash.Message));

        async Task<string> CreateAsync(string parents) => (await Runner.RunAsync(repo, ["hash-object", "-t", "commit", "-w", "--stdin", "--literally"],
            $"tree {tree}\n{parents}author Ada <ada@example.com> 1700000000 {zone}\ncommitter Ada <ada@example.com> 1700000000 {zone}\n\nOdd\n\nBody\n")).Output.Trim();
    }

    [Theory]
    [InlineData("2027-01-01T14:03:22+05:30", "0", "2027-01-01T08:33:22Z")]
    [InlineData("", "0", "1970-01-01T00:00:00Z")]
    [InlineData("", "", "1970-01-01T00:00:00Z")]
    [InlineData("odd", "9223372036854775807", "9999-12-31T23:59:59Z")]
    [InlineData("odd", "-9223372036854775808", "0001-01-01T00:00:00Z")]
    public void Any_text_gives_a_date(string text, string seconds, string expected) =>
        Assert.Equal(DateTimeOffset.Parse(expected), GitDate.Parse(text, seconds));
}
