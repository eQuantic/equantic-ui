namespace BenchBoard.Harness.Reporting.Published;

/// <summary>
/// The headline of one framework, over the cold loads of <c>/</c>: the total bytes until the first working click, that
/// click's time, and the first paint (FCP) of the same loads.
/// </summary>
public sealed record HeadlineRow(string Framework, Figure Bytes, Figure FirstClick, Figure FirstPaint);
