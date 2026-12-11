using System.Text;
using BenchBoard.Harness.Frameworks;

namespace BenchBoard.Harness.Reporting;

/// <summary>
/// Writes <c>REPORT.md</c> from a run's raw rounds. It is the only author of a published number: the file
/// committed with no run behind it is this writer's output for <see cref="RunSummary.Empty"/>, every value the
/// placeholder, and the first published run is the same writer given the run.
/// </summary>
public sealed class ReportWriter(FrameworkCatalog catalog)
{
    private static readonly string[] Gestures = ["toggle", "filter typing", "route change", "sort 1,000 rows", "inline edit", "form submit"];

    public string Render(RunSummary summary, IReadOnlyList<RunIndexEntry> history)
    {
        var figures = new Figures(summary);
        var report = new StringBuilder();
        report.AppendLine("# BenchBoard report");
        report.AppendLine();
        report.AppendLine("> Written by the harness (`benchmarks/harness`) from a run's raw JSON, and never by hand. "
            + "The method and its fairness rules are in [README.md](README.md).");
        if (summary.IsEmpty)
        {
            report.AppendLine(">");
            report.AppendLine($"> No run has been published yet: every value below is {Placeholder.Token}, and the first published run replaces each of them.");
        }

        report.AppendLine();
        Header(report, summary, figures);
        Headline(report, summary, figures);
        Parity(report, summary, figures);
        Bytes(report, summary, figures);
        Time(report, summary, figures);
        Latency(report, summary, figures);
        Memory(report, summary, figures);
        Context(report, summary, figures);
        Screenshots(report, summary, figures);
        Limitations(report);
        History(report, history);
        return report.ToString();
    }

    private static void Header(StringBuilder report, RunSummary summary, Figures figures)
    {
        var run = summary.Metadata;
        var environment = summary.Environment;
        report.AppendLine("## This run");
        report.AppendLine();
        report.AppendLine(new MarkdownTable("", "")
            .Row("Run", figures.Text(run?.RunId))
            .Row("Date", figures.Text(run?.StartedAt.ToString("yyyy-MM-dd HH:mm 'UTC'")))
            .Row("eQuantic.UI commit", figures.Text(run?.Commit))
            .Row("Release", figures.Text(run is null ? null : run.ReleaseTag ?? "not a release tag"))
            .Row("Mode", figures.Text(run is null ? null : run.Quick ? "quick (a smoke run: not publishable)" : "main run"))
            .Row("Rounds", figures.Text(run is null ? null : $"{run.Rounds} (the first is the warm-up, kept and not counted), {run.DetailRounds} with interactions and memory"))
            .Row("Seed", figures.Text(run?.Seed.ToString()))
            .Row("Machine", figures.Text(environment is null ? null : $"{environment.Runner}: {environment.Cpu}, {environment.Cores} cores, {environment.RamBytes / (1024L * 1024 * 1024)} GB, {environment.Os}"))
            .Row("Environment", summary.IsEmpty ? Placeholder.Token : "[ENVIRONMENT.md](ENVIRONMENT.md)")
            .ToString());
    }

    private void Headline(StringBuilder report, RunSummary summary, Figures figures)
    {
        report.AppendLine("## The headline");
        report.AppendLine();
        report.AppendLine(new ReadmeSummary(catalog).Table(summary));
    }

    private void Parity(StringBuilder report, RunSummary summary, Figures figures)
    {
        report.AppendLine("## Parity");
        report.AppendLine();
        report.AppendLine("The three apps are driven through the same gestures by the same ids before anything is measured, and the run fails if "
            + "the DOM they leave differs at any step.");
        report.AppendLine();
        var parity = summary.Parity;
        report.AppendLine(new MarkdownTable("Check", "Result")
            .Row("Steps compared", figures.Number(parity is null ? null : parity.Frameworks.Values.FirstOrDefault()?.Count))
            .Row("Differences", figures.Number(parity?.Differences.Count))
            .Row("Outcome", figures.Text(parity is null ? null : parity.Passed ? "passed" : "FAILED"))
            .ToString());
    }

    private void Bytes(StringBuilder report, RunSummary summary, Figures figures)
    {
        report.AppendLine("## Bytes on the wire until the first working click");
        report.AppendLine();
        report.AppendLine("The total page, always: every response the browser downloaded (headers included, compressed as each server sent it) "
            + "plus the frames of a WebSocket circuit, until the first click that worked. Median over the counted rounds, on a weak 4G.");
        report.AppendLine();
        var table = new MarkdownTable("Framework", "`/` cold", "`/` warm", "`/grid` cold", "`/grid` warm", "`/form` cold", "`/form` warm");
        foreach (var framework in catalog.All)
        {
            table.Row([framework.Name, .. Route.All.SelectMany(route => new[]
            {
                figures.Bytes(summary.Bytes(framework.Id, route.Path, "cold").Median),
                figures.Bytes(summary.Bytes(framework.Id, route.Path, "warm").Median),
            })]);
        }

        report.AppendLine(table.ToString());
        report.AppendLine("Warm is a second load in the same browser. Chromium stores nothing it loaded over a certificate it was told to ignore, "
            + "and the proxy's is a local one, so in this setup a warm load downloads what a cold one did: the column is kept, and a reader must not take it for a cache hit.");
        report.AppendLine();
        report.AppendLine("KB is 1,024 bytes. What each server said in `Content-Encoding`, as the number of responses of a cold load of each route:");
        report.AppendLine();
        var encodings = new MarkdownTable("Framework", "`/`", "`/grid`", "`/form`", "Protocol");
        foreach (var framework in catalog.All)
        {
            encodings.Row([framework.Name, .. Route.All.Select(route => figures.Text(summary.EncodingMix(framework.Id, route.Path))), figures.Text(summary.Protocols(framework.Id))]);
        }

        report.AppendLine(encodings.ToString());
    }

    private void Time(StringBuilder report, RunSummary summary, Figures figures)
    {
        report.AppendLine("## Time to the first working click, FCP and LCP");
        report.AppendLine();
        report.AppendLine($"From the start of the navigation, on a cold load under a weak 4G ({NetworkProfile.Weak4G.Description}). "
            + "The first working click is the first click whose result the harness sees in the DOM. Median, then p95.");
        report.AppendLine();
        var table = new MarkdownTable("Framework", "Route", "First working click", "p95", "FCP", "LCP", "Warm: first working click");
        foreach (var framework in catalog.All)
        {
            foreach (var route in Route.All)
            {
                var click = summary.FirstClick(framework.Id, route.Path, "cold");
                table.Row(framework.Name, $"`{route.Path}`", figures.Millis(click.Median), figures.Millis(click.P95),
                    figures.Millis(summary.Fcp(framework.Id, route.Path).Median), figures.Millis(summary.Lcp(framework.Id, route.Path).Median),
                    figures.Millis(summary.FirstClick(framework.Id, route.Path, "warm").Median));
            }
        }

        report.AppendLine(table.ToString());
    }

    private void Latency(StringBuilder report, RunSummary summary, Figures figures)
    {
        report.AppendLine("## Click latency after load");
        report.AppendLine();
        report.AppendLine("From the action to the paint of its result, inside the page, over the repetitions of every counted round (a few more are thrown away first). "
            + $"Median / p95. The browser's network emulation shapes HTTP and does not shape a WebSocket (measured: Blazor Server's toggle on the weak 4G took about three times its unthrottled time, from the {NetworkProfile.Weak4G.CpuSlowdown}x CPU slowdown, and nothing like the {NetworkProfile.Weak4G.LatencyMs} ms round trip), "
            + "so the weak 4G column understates what Blazor Server's circuit costs on a real mobile network. It is a limitation of this method, stated here and not corrected for.");
        report.AppendLine();
        foreach (var profile in new[] { NetworkProfile.Weak4G, NetworkProfile.Unthrottled })
        {
            report.AppendLine($"Profile `{profile.Name}`:");
            report.AppendLine();
            var table = new MarkdownTable(["Gesture", .. catalog.All.Select(framework => framework.Name)]);
            foreach (var gesture in Gestures)
            {
                table.Row([gesture, .. catalog.All.Select(framework =>
                {
                    var latency = summary.Latency(framework.Id, gesture, profile.Name);
                    return $"{figures.Millis(latency.Median)} / {figures.Millis(latency.P95)}";
                })]);
            }

            report.AppendLine(table.ToString());
        }
    }

    private void Memory(StringBuilder report, RunSummary summary, Figures figures)
    {
        report.AppendLine("## Memory");
        report.AppendLine();
        report.AppendLine("The browser's JS heap after a garbage collection. A WebAssembly app keeps its own memory in an ArrayBuffer that the JS heap does not count, "
            + "so for Blazor WebAssembly the figure is only what the JavaScript side holds, and it understates the page.");
        report.AppendLine();
        var labels = summary.IsEmpty
            ? ["after loading `/`", "after loading `/grid`", "after loading `/form`", "after navigating the routes"]
            : catalog.All.SelectMany(framework => summary.HeapLabels(framework.Id)).Distinct().ToArray();
        var heap = new MarkdownTable(["Browser heap", .. catalog.All.Select(framework => framework.Name)]);
        foreach (var label in labels)
        {
            heap.Row([label, .. catalog.All.Select(framework => figures.Megabytes(summary.Heap(framework.Id, label).Median))]);
        }

        report.AppendLine(heap.ToString());
        report.AppendLine("The server process's resident memory per connected session: what it grew by with that many browsers connected, divided by their number. "
            + "All three are measured, not only the one that keeps its components on the server. It is resident memory, which includes what the garbage collector has freed and not yet returned, so a small count can read as nothing or even as a negative growth.");
        report.AppendLine();
        var counts = summary.IsEmpty ? [1, 10, 50] : summary.SessionCounts;
        var sessions = new MarkdownTable(["Sessions", .. catalog.All.Select(framework => framework.Name)]);
        foreach (var count in counts)
        {
            sessions.Row([count.ToString(), .. catalog.All.Select(framework => figures.Kilobytes(summary.SessionBytes(framework.Id, count).Median))]);
        }

        report.AppendLine(sessions.ToString());
    }

    private void Context(StringBuilder report, RunSummary summary, Figures figures)
    {
        report.AppendLine("## Context");
        report.AppendLine();
        report.AppendLine("The published artifact is the publish folder as a package consumer's would be: eQuantic.UI's app builds against this repository's projects, and its publish leaves out their documentation files and symbols, as a publish from the packages does. "
            + "The lines of code count the same BenchBoard files in all three: the three pages, the layout, the startup (`Program.cs`, and the browser's too for WebAssembly) and the stylesheet where the visual target is written apart from the pages. "
            + "They leave out the template's scaffolding the contract asks for none of (Blazor's reconnect modal, error and not-found pages, root component and router) and the data all three share.");
        report.AppendLine();
        var table = new MarkdownTable("Framework", "Published artifact", "Lines of code (`cloc`)", "Clean build", "Works offline after load", "Rounds counted", "Failed rounds", "Failed loads");
        foreach (var framework in catalog.All)
        {
            var facts = summary.Facts(framework.Id);
            table.Row(framework.Name,
                figures.Megabytes(facts?.PublishedBytes),
                figures.Number(facts?.CodeLines),
                figures.Seconds(facts?.BuildSeconds),
                figures.Bool(summary.OfflineWorks(framework.Id), "yes", "no"),
                figures.Number(summary.IsEmpty ? null : summary.CountedRounds(framework.Id)),
                figures.Number(summary.IsEmpty ? null : summary.FailedRounds(framework.Id)),
                figures.Number(summary.IsEmpty ? null : summary.FailedLoads(framework.Id)));
        }

        report.AppendLine(table.ToString());
    }

    private void Screenshots(StringBuilder report, RunSummary summary, Figures figures)
    {
        report.AppendLine("## Screenshots");
        report.AppendLine();
        report.AppendLine("The three apps share one visual target. Each route as each app drew it:");
        report.AppendLine();
        var table = new MarkdownTable(["Route", .. catalog.All.Select(framework => framework.Name)]);
        foreach (var route in Route.All)
        {
            table.Row([$"`{route.Path}`", .. catalog.All.Select(framework =>
                summary.IsEmpty ? Placeholder.Token : summary.Screenshot(framework.Id, route.Path) is { } path ? $"![{framework.Name} {route.Path}]({path})" : "no data")]);
        }

        report.AppendLine(table.ToString());
    }

    private static void Limitations(StringBuilder report)
    {
        report.AppendLine("## What this does not say");
        report.AppendLine();
        report.AppendLine("- One app, three implementations of it.");
        report.AppendLine("- Chromium only.");
        report.AppendLine("- An emulated network and CPU, not a real phone on a real network.");
        report.AppendLine("- WebAssembly memory is measured with the caveat stated above.");
        report.AppendLine("- No PWA and no offline mode in the main run; the offline column says only what survives a lost connection after the page loaded.");
        report.AppendLine("- Blazor Server will send the fewest bytes up front and Blazor WebAssembly costs the server almost nothing per user; both are stable and supported by Microsoft, and eQuantic.UI is a development preview.");
        report.AppendLine();
    }

    private static void History(StringBuilder report, IReadOnlyList<RunIndexEntry> history)
    {
        report.AppendLine("## History");
        report.AppendLine();
        var table = new MarkdownTable("Run", "Date", "Commit", "Release", "Raw data");
        if (history.Count == 0)
        {
            table.Row(Placeholder.Token, Placeholder.Token, Placeholder.Token, Placeholder.Token, Placeholder.Token);
        }

        foreach (var entry in history.OrderByDescending(entry => entry.StartedAt))
        {
            table.Row(entry.RunId, entry.StartedAt.ToString("yyyy-MM-dd"), entry.Commit, entry.ReleaseTag ?? "not a release tag", $"[`{entry.Folder}`]({entry.Folder}/)");
        }

        report.AppendLine(table.ToString());
    }
}
