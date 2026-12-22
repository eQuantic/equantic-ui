namespace BenchBoard.Harness.Reporting.Published;

/// <summary>The browser's heap and the server's memory per session.</summary>
public sealed record MemoryTables(IReadOnlyList<HeapRow> Heap, IReadOnlyList<SessionRow> Sessions);
