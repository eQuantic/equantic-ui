namespace BenchBoard.Harness.Results;

/// <summary>The browser's JS heap in use after a garbage collection, at a named point of the page's life.</summary>
public sealed record HeapResult(string Label, long UsedBytes, string? Error);
