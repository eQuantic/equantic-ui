namespace BenchBoard.Harness.Editors.Results;

/// <summary>One of the edits that reach many lines at once, or the jump to the last: how long until what it leaves was painted.</summary>
public sealed record BulkResult(string Gesture, IReadOnlyList<double> SamplesMs, string? Error);
