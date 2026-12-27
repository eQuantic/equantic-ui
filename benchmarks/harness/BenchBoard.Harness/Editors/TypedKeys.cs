namespace BenchBoard.Harness.Editors;

/// <summary>A text typed: how long each key took to the frame that showed it, and the main thread's time for one.</summary>
public sealed record TypedKeys(IReadOnlyList<double> ShownMs, double MainThreadMsPerKey);
