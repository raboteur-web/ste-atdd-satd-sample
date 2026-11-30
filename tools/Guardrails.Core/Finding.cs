namespace Guardrails.Core;

public sealed record Finding(string File, int Line, string Rule, string Message)
{
    public override string ToString() => $"{File}:{Line}: [{Rule}] {Message}";
}
