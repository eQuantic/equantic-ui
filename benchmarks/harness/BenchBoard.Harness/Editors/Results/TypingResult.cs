namespace BenchBoard.Harness.Editors.Results;

/// <summary>Keys typed in the middle of a document: how long each took to be shown, and the main thread's time per key of each text.</summary>
public sealed record TypingResult(string Document, IReadOnlyList<double> ShownMs, IReadOnlyList<double> MainThreadMsPerKey, string? Error);
