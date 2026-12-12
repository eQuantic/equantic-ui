namespace BenchBoard.Harness.Reporting.Published;

/// <summary>One gesture, with each framework's latency.</summary>
public sealed record LatencyRow(string Gesture, IReadOnlyList<LatencyCell> Frameworks);
