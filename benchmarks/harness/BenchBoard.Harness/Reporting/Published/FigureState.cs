namespace BenchBoard.Harness.Reporting.Published;

/// <summary>
/// What a value of <c>REPORT.json</c> is, which the Markdown says with the words of its cell: a value with no run
/// behind the report is <see cref="Pending"/> (<c>‹pending›</c>), one that no round produced is <see cref="Missing"/>
/// ("no data"), one whose every load failed is <see cref="Failed"/> (<c>failed (n of m)</c>), and the rest is measured.
/// </summary>
public enum FigureState
{
    Pending,
    Missing,
    Failed,
    Measured,
}
