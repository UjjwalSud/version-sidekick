using VersionSidekick.Infrastructure.Logs;
using static VersionSidekick.Tests.Common.TempRepositories;

namespace VersionSidekick.Tests.Infrastructure;

/// <summary>Every secret here is made up. Those with a known form are put together while the test runs, so that no scanner takes them for real ones.</summary>
public sealed class LogCleanerTests : LiveServices
{
    private const string Secret = "Zx9kQ7vLm2Rt5Wb8";

    public static TheoryData<string> Texts =>
    [
        $"fatal: unable to access 'https://ada:{Secret}@example.com/shop.git/'",
        $"fatal: unable to access 'https://{Secret}@example.com/shop.git/'",
        $"fatal: unable to access 'https://ada:with/{Secret}@example.com/shop.git/'",
        $"https://example.com/shop.git?sig={Secret}&x=1",
        $"Authorization: Basic {Secret}",
        $"\"authorization\": \"{Secret}\"",
        $"http.extraheader=AUTHORIZATION: bearer {Secret}",
        $"Bearer {Secret}",
        $"sent basic {Secret}==",
        $"password: my {Secret}",
        $"PASSWORD={Secret}",
        $"DB_PASSWORD='{Secret}'",
        $"\"client_secret\" : \"{Secret}\"",
        $"ApiKey={Secret}",
        $"api_key: {Secret}",
        $"access-token = {Secret}",
        $"Cookie: id={Secret}",
        $"tool --password {Secret}",
        $"tool --auth-token {Secret}",
        "gh" + $"p_{Secret}{Secret}",
        "gh" + $"s_{Secret}.{Secret}",
        "github" + $"_pat_{Secret}_{Secret}",
        "gl" + $"pat-{Secret}abcd",
        "AK" + "IAQ7VLM2RT5WB8ZX9K",
        $"found {Secret}/{Secret}+Ab9cDe",
        $"{Secret}{Secret}{Secret}abcd",
        "ey" + $"J{Secret}.ey{Secret}.{Secret}",
        $"-----BEGIN OPENSSH PRIVATE KEY-----\n{Secret}\n{Secret}\n-----END OPENSSH PRIVATE KEY-----",
    ];

    [Theory]
    [MemberData(nameof(Texts))]
    public void Secrets_are_removed_wherever_they_are(string text)
    {
        var error = new InvalidOperationException($"Failed\n{text}", new AggregateException(new IOException(text), new GitException(GitErrorKind.Other, $"fatal: {text}") { IsGitOutput = true }));
        foreach (var cleaned in new[] { LogCleaner.Clean(text, LogCleaner.MaxMessage), LogCleaner.Clean($"git clone {text} now", LogCleaner.MaxMessage), LogCleaner.GetMessage(error) })
        {
            Assert.DoesNotContain(Secret, cleaned);
            Assert.DoesNotContain("QVLM2RT5", cleaned.Replace("7", ""));
        }
        Assert.StartsWith("Failed\n", LogCleaner.GetMessage(error));
    }

    [Theory]
    [InlineData("fatal: Authentication failed for 'https://example.com/shop.git/'")]
    [InlineData("error: failed to push some refs to 'https://example.com/shop.git'")]
    [InlineData("fatal: could not read Password for 'https://example.com': terminal prompts disabled")]
    [InlineData(@"Open D:\Samples\shop-api [D:\Samples\web@2]")]
    [InlineData("bad object 3f786850e387550fdab836ed7e6dc881de23001b")]
    [InlineData("   at VersionSidekick.Infrastructure.Common.GitRunner.RunCoreAsync[T](String workingDirectory, CancellationToken ct)")]
    public void Useful_text_stays(string text) => Assert.Equal(text, LogCleaner.Clean(text, LogCleaner.MaxMessage));

    [Fact]
    public void The_users_own_folder_is_not_named()
    {
        var folder = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        Assert.Equal(@"Open %USERPROFILE%\shop-api", LogCleaner.Clean($@"Open {folder}\shop-api", 100));
        Assert.Equal("in %USERPROFILE%/shop-api", LogCleaner.Clean($"in {folder.Replace('\\', '/').ToUpperInvariant()}/shop-api", 100));
        Assert.Equal($"{folder}-old", LogCleaner.Clean($"{folder}-old", 100));
    }

    [Fact]
    public void Long_text_is_shortened_after_the_secrets_are_gone()
    {
        Assert.Equal("aaaa…", LogCleaner.Clean("aaaaaaaaaa", 5));
        var text = new string('a', LogCleaner.MaxMessage - 20) + " token=" + Secret + Secret;
        Assert.DoesNotContain("Zx9", LogCleaner.GetMessage(new IOException(text)));
        Assert.Equal(LogCleaner.MaxMessage, LogCleaner.GetMessage(new IOException(new string('a', 9_000))).Length);
    }

    [Fact]
    public async Task What_a_hook_prints_is_not_recorded()
    {
        var repo = await Temp.CreateAsync();
        Write(repo, "a.txt", "a");
        await GitAsync(repo, "add", "a.txt");
        Write(repo, ".git/hooks/pre-commit", $"#!/bin/sh\necho 'deploying with {Secret}' >&2\nexit 1\n");
        var error = await Assert.ThrowsAsync<GitException>(() => Changes.CommitAsync(repo, "First"));
        Assert.Contains(Secret, error.Message); // Git Output shows everything, as before.
        Assert.Equal("Other", LogCleaner.GetMessage(error));
    }

    [Fact]
    public async Task Gits_own_error_lines_are_recorded()
    {
        var error = await Assert.ThrowsAsync<GitException>(() => Repositories.OpenAsync(Temp.Root));
        Assert.StartsWith("NotARepository\nfatal: not a git repository", LogCleaner.GetMessage(error));
        // Text that the app wrote itself is complete.
        error = await Assert.ThrowsAsync<GitException>(() => Repositories.OpenAsync(@"D:\no such folder"));
        Assert.Equal("FolderNotFound\nThe folder 'D:\\no such folder' does not exist.", LogCleaner.GetMessage(error));
    }
}
