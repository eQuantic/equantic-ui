namespace BenchBoard.Harness.Reporting.Published;

/// <summary>The unit a <see cref="Figure"/> of <c>REPORT.json</c> is stated in: bytes are bytes, never KB or MB.</summary>
public enum FigureUnit
{
    Bytes,
    Milliseconds,
    Seconds,
    Count,
    Percent,
}
