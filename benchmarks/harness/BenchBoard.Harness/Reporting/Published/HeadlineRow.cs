namespace BenchBoard.Harness.Reporting.Published;

/// <summary>The headline of one framework: the total bytes until the first working click on a cold <c>/</c>, and that click's time.</summary>
public sealed record HeadlineRow(string Framework, Figure Bytes, Figure FirstClick);
