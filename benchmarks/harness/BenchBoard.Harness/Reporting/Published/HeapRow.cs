namespace BenchBoard.Harness.Reporting.Published;

/// <summary>The browser's JS heap after a garbage collection at one moment of the visit (<c>after loading /grid</c>), per framework.</summary>
public sealed record HeapRow(string Label, IReadOnlyList<FrameworkFigure> Frameworks);
