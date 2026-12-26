using static VersionSidekick.Tests.Common.TempRepositories;

namespace VersionSidekick.Tests.Infrastructure;

/// <summary>These change environment variables, so they never run at the same time as other tests.</summary>
[CollectionDefinition(nameof(EnvironmentTests), DisableParallelization = true)]
public sealed class EnvironmentCollection;

[Collection(nameof(EnvironmentTests))]
public sealed class EnvironmentTests : LiveServices
{
    [Fact]
    public async Task Missing_git_is_reported()
    {
        var repo = await Temp.CreateAsync();
        await WithVariableAsync("PATH", "", () => FailsAsync(GitErrorKind.GitNotFound, () => Repositories.OpenAsync(repo)));
    }

    [Fact]
    public async Task Repository_owned_by_someone_else_is_reported()
    {
        var repo = await Temp.CreateAsync();
        await WithVariableAsync("GIT_TEST_ASSUME_DIFFERENT_OWNER", "1", () => FailsAsync(GitErrorKind.UnsafeRepository, () => Repositories.OpenAsync(repo)));
    }

    private static async Task WithVariableAsync(string name, string value, Func<Task> action)
    {
        var before = Environment.GetEnvironmentVariable(name);
        Environment.SetEnvironmentVariable(name, value);
        try
        {
            await action();
        }
        finally
        {
            Environment.SetEnvironmentVariable(name, before);
        }
    }
}
