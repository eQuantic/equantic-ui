using BenchBoard.Harness.Frameworks;

namespace BenchBoard.Harness.Measurement;

/// <summary>The gestures that share a page: the route they start on, loaded once.</summary>
public sealed record GestureGroup(Route Route, IReadOnlyList<GestureSpec> Gestures);
