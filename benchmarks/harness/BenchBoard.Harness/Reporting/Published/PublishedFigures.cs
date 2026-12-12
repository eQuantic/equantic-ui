namespace BenchBoard.Harness.Reporting.Published;

/// <summary>
/// Turns a figure into a value of <c>REPORT.json</c>, by the rule <see cref="Figures"/> writes a cell by: with no run
/// behind the report every value is pending, and with a run a figure no round produced is missing.
/// </summary>
public sealed class PublishedFigures(RunSummary summary)
{
    public Figure Of(double? value, FigureUnit unit) =>
        new(summary.IsEmpty ? FigureState.Pending : value is null ? FigureState.Missing : FigureState.Measured,
            summary.IsEmpty ? null : value, unit);

    public Fact Text(string? text) =>
        new(summary.IsEmpty ? FigureState.Pending : string.IsNullOrEmpty(text) ? FigureState.Missing : FigureState.Measured,
            summary.IsEmpty || string.IsNullOrEmpty(text) ? null : text);

    public Verdict Answer(bool? value) =>
        new(summary.IsEmpty ? FigureState.Pending : value is null ? FigureState.Missing : FigureState.Measured,
            summary.IsEmpty ? null : value);

    /// <summary>
    /// A headline figure, which counts the loads behind it the way the headline's cell does: all of them failed is
    /// <see cref="FigureState.Failed"/> with the count and no value, some of them is the value with the count.
    /// </summary>
    public Figure Headline(string framework, string route, double? value, FigureUnit unit)
    {
        var figure = Of(value, unit);
        var (failed, total) = summary.LoadCounts(framework, route, "cold");
        if (summary.IsEmpty || failed == 0) return figure;
        return failed == total
            ? new Figure(FigureState.Failed, null, unit, failed, total)
            : figure with { Failed = failed, Of = total };
    }
}
