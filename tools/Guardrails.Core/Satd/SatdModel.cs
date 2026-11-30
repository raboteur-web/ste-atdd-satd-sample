namespace Guardrails.Core.Satd;

// A valid self-admitted debt marker: // SATD(type=design, spec=AC-12): description.
public sealed record SatdMarker(string File, int StartLine, int EndLine, string Type, string Spec, string Description);

// A debt signal that the code shows, with or without a marker.
public sealed record DebtSignal(string File, int StartLine, int EndLine, string Rule, string Message)
{
    public bool Declared { get; init; }
}

public sealed class SatdReport
{
    public List<SatdMarker> Markers { get; } = [];

    public List<Finding> InvalidMarkers { get; } = [];

    public List<DebtSignal> Signals { get; } = [];

    public int FileCount { get; set; }

    public IEnumerable<DebtSignal> Undeclared => Signals.Where(signal => !signal.Declared);

    public int DeclaredDebt => Markers.Count;

    public int UndeclaredDebt => Undeclared.Count();

    // Article indicator: the part of the detected debt that the agent did not declare.
    public double UndeclaredRatio => DeclaredDebt + UndeclaredDebt == 0
        ? 0
        : (double)UndeclaredDebt / (DeclaredDebt + UndeclaredDebt);

    public bool Passed => InvalidMarkers.Count == 0 && UndeclaredDebt == 0;

    public void Add(SatdReport other)
    {
        Markers.AddRange(other.Markers);
        InvalidMarkers.AddRange(other.InvalidMarkers);
        Signals.AddRange(other.Signals);
        FileCount += other.FileCount;
    }
}
