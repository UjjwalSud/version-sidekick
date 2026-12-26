namespace VersionSidekick.Infrastructure.Common;

public record GitResult(int ExitCode, string Output, string Error);
