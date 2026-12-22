namespace BenchBoard.Harness.Results;

/// <summary>The latency of one gesture over its repetitions, each in milliseconds from the action to the paint of its result.</summary>
public sealed record InteractionResult(string Gesture, string Profile, IReadOnlyList<double> SamplesMs, string? Error);
