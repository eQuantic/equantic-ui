namespace BenchBoard.Harness.Reporting.Published;

/// <summary>
/// The first working click on one route: its median and p95 on a cold load, the cold load's FCP and LCP, and the
/// median of a warm load's first working click.
/// </summary>
public sealed record ClickRoute(string Route, Figure Median, Figure P95, Figure Fcp, Figure Lcp, Figure Warm);
