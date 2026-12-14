namespace BenchBoard.Harness.Reporting.Published;

/// <summary>A framework's time to the first working click, FCP and LCP, per route.</summary>
public sealed record ClickRow(string Framework, IReadOnlyList<ClickRoute> Routes);
