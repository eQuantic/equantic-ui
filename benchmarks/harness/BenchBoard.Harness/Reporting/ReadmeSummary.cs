using BenchBoard.Harness.Frameworks;

namespace BenchBoard.Harness.Reporting;

/// <summary>
/// The headline of the benchmark: the total bytes until the first working click on <c>/</c> and the time to
/// that click, for the three. It is written into the report and, between its markers, into the root README.
/// </summary>
public sealed class ReadmeSummary(FrameworkCatalog catalog)
{
    public const string Open = "<!-- eq:bench-summary -->";
    public const string Close = "<!-- /eq:bench-summary -->";

    public string Table(RunSummary summary)
    {
        var figures = new Figures(summary);
        var table = new MarkdownTable("", "Total bytes to interactive on `/` (cold)", "Time to the first working click on `/`");
        foreach (var framework in catalog.All)
        {
            table.Row(framework.Name,
                figures.Bytes(summary.Bytes(framework.Id, Route.Items.Path, "cold").Median),
                figures.Millis(summary.FirstClick(framework.Id, Route.Items.Path, "cold").Median));
        }

        return table.ToString();
    }

    /// <summary>The block the README holds between its markers.</summary>
    public string Section(RunSummary summary)
    {
        var figures = new Figures(summary);
        var run = summary.Metadata;
        return $"""
            {Table(summary)}
            Cold load on a weak 4G (1.6 Mbps, 150 ms RTT) with a 4x slower CPU, over HTTP/2 behind one proxy, median of the counted rounds. Run {figures.Text(run?.RunId)}, commit {figures.Text(run?.Commit)}.
            The method, every figure and the raw data are in [benchmarks/REPORT.md](benchmarks/REPORT.md); the fairness rules are in [benchmarks/README.md](benchmarks/README.md).
            """;
    }
}
