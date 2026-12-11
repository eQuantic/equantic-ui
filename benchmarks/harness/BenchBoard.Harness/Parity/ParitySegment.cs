using BenchBoard.Harness.Frameworks;

namespace BenchBoard.Harness.Parity;

/// <summary>A route loaded fresh, and the steps driven on it. Its first step is the loaded page itself.</summary>
public sealed record ParitySegment(string Name, Route Route, IReadOnlyList<ParityStep> Steps);
