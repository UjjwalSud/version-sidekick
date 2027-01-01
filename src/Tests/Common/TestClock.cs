namespace VersionSidekick.Tests.Common;

/// <summary>A clock that a test sets itself, in a time zone five and a half hours ahead.</summary>
public sealed class TestClock(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override TimeZoneInfo LocalTimeZone { get; } = TimeZoneInfo.CreateCustomTimeZone("Test", TimeSpan.FromHours(5.5), "Test", "Test");

    public override DateTimeOffset GetUtcNow() => Now.ToUniversalTime();
}
