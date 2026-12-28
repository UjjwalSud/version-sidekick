namespace VersionSidekick.Presentation.Output;

/// <summary>A line of the Git Output panel. Empty lines separate operations.</summary>
public record OutputLineViewModel(string Text, OutputKind Kind = OutputKind.Normal);
