namespace BenchBoard.Harness.Reporting.Published;

/// <summary>The click latencies after load under one profile.</summary>
public sealed record LatencyTable(ProfileFacts Profile, IReadOnlyList<LatencyRow> Gestures);
