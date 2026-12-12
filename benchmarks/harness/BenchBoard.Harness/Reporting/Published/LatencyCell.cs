namespace BenchBoard.Harness.Reporting.Published;

/// <summary>One framework's latency of one gesture: median and p95.</summary>
public sealed record LatencyCell(string Framework, Figure Median, Figure P95);
