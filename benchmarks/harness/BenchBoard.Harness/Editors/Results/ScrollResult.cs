namespace BenchBoard.Harness.Editors.Results;

/// <summary>One scroll of a long document: how long each frame took, and how many of them had a hole in the middle of the view.</summary>
public sealed record ScrollResult(string Document, IReadOnlyList<double> FrameMs, int Holes, string? Error);
