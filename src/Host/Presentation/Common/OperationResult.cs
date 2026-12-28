namespace VersionSidekick.Presentation.Common;

/// <summary>What the user is told after an operation.</summary>
public record OperationResult(string Text, OutputKind Kind = OutputKind.Normal)
{
    public static implicit operator OperationResult(string text) => new(text);
}
