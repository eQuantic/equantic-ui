using BenchBoard.Harness.Frameworks;

namespace BenchBoard.Harness.Reporting;

/// <summary>
/// The headline of the benchmark, over the cold loads of <c>/</c>: the total bytes until the first working click,
/// the time to that click and the first paint (FCP) of the same loads, for the three. It is written into the report
/// and, between its markers, into the root README.
/// </summary>
public sealed class ReadmeSummary(FrameworkCatalog catalog)
{
    public const string Open = "<!-- eq:bench-summary -->";
    public const string Close = "<!-- /eq:bench-summary -->";

    public string Table(RunSummary summary)
    {
        var figures = new Figures(summary);
        var table = new MarkdownTable("", "Total bytes to interactive on `/` (cold)", "Time to the first working click on `/`",
            "First paint (FCP) on `/`");
        foreach (var framework in catalog.All)
        {
            table.Row(framework.Name,
                Headline(summary, figures, framework.Id, figures.Bytes(summary.Bytes(framework.Id, Route.Items.Path, "cold").Median)),
                Headline(summary, figures, framework.Id, figures.Millis(summary.FirstClick(framework.Id, Route.Items.Path, "cold").Median)),
                Headline(summary, figures, framework.Id, figures.Millis(summary.Fcp(framework.Id, Route.Items.Path).Median)));
        }

        return table.ToString();
    }

    /// <summary>
    /// A headline cell. A framework whose cold loads of the list failed says so and says how many, so that
    /// "no data" is never the reading of a failure: all failed is <c>failed (n of m)</c>, some is the figure and the count.
    /// </summary>
    private static string Headline(RunSummary summary, Figures figures, string framework, string figure)
    {
        var (failed, total) = summary.LoadCounts(framework, Route.Items.Path, "cold");
        if (summary.IsEmpty || failed == 0) return figure;
        return failed == total ? $"failed ({failed} of {total})" : $"{figure} ({failed} of {total} failed)";
    }

    /// <summary>The block the README holds between its markers.</summary>
    public string Section(RunSummary summary)
    {
        var figures = new Figures(summary);
        var run = summary.Metadata;
        return $"""
            {Table(summary)}
            Cold load on a weak 4G ({NetworkProfile.Weak4G.Description}), over HTTP/2 behind one proxy, median of the counted rounds. Run {figures.Text(run?.RunId)}, commit {figures.Text(run?.Commit)}.
            The method, every figure and the raw data are in [benchmarks/REPORT.md](benchmarks/REPORT.md); the fairness rules are in [benchmarks/README.md](benchmarks/README.md).
            """;
    }
}
