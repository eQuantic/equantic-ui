using System.Text.Json;
using System.Text.Json.Serialization;
using BenchBoard.Harness.Frameworks;
using BenchBoard.Harness.Measurement;
using BenchBoard.Harness.Reporting.Published;

namespace BenchBoard.Harness.Reporting;

/// <summary>
/// Writes <c>REPORT.json</c>, the figures of <c>REPORT.md</c> for a program to read: the site's benchmark page is
/// built from it. It asks <see cref="RunSummary"/> the same questions the Markdown writer asks, and states each answer
/// as a raw value with its unit and its state, so a reader formats it in its own language and never mistakes a
/// pending, missing or failed figure for a number.
/// </summary>
public sealed class ReportJsonWriter(FrameworkCatalog catalog)
{
    /// <summary>The version of the file's shape, which moves when a member is renamed or removed.</summary>
    public const int Schema = 1;

    /// <summary>The rows of the memory tables before any run, as <c>REPORT.md</c> lists them, in plain words.</summary>
    private static readonly string[] PendingHeapLabels = [.. Route.All.Select(route => $"after loading {route.Path}"), "after navigating the routes"];

    private static readonly int[] PendingSessionCounts = [1, 10, 50];

    private readonly JsonSerializerOptions _options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    private readonly IReadOnlyList<string> _gestures =
        new GestureCatalog().Groups.SelectMany(group => group.Gestures).Select(gesture => gesture.Name).ToArray();

    /// <summary>The file for a run, or for none; <paramref name="folder"/> is where its raw data is, relative to <c>benchmarks/</c>.</summary>
    public string Render(RunSummary summary, string? folder) =>
        JsonSerializer.Serialize(Report(summary, folder), _options) + "\n";

    public PublishedReport Report(RunSummary summary, string? folder)
    {
        var figures = new PublishedFigures(summary);
        return new PublishedReport(
            Schema,
            summary.IsEmpty ? FigureState.Pending : FigureState.Measured,
            Run(summary, folder),
            Profile(NetworkProfile.Weak4G),
            catalog.All.Select(framework => new FrameworkFacts(framework.Id, framework.Name)).ToArray(),
            Route.All.Select(route => route.Path).ToArray(),
            Headline(summary, figures),
            Parity(summary, figures),
            Bytes(summary, figures),
            FirstClick(summary, figures),
            Latency(summary, figures),
            Memory(summary, figures),
            Context(summary, figures));
    }

    private static RunFacts Run(RunSummary summary, string? folder)
    {
        var run = summary.Metadata;
        var environment = summary.Environment;
        return new RunFacts(
            run?.RunId,
            run?.StartedAt,
            run?.Commit,
            run?.ReleaseTag,
            run?.Quick,
            run?.Rounds,
            run?.DetailRounds,
            run?.Seed,
            environment is null ? null : $"{environment.Runner}: {environment.Cpu}, {environment.Cores} cores, {environment.RamBytes / (1024L * 1024 * 1024)} GB, {environment.Os}",
            summary.IsEmpty ? null : folder);
    }

    private static ProfileFacts Profile(NetworkProfile profile) =>
        new(profile.Name, profile.Description, profile.LatencyMs, profile.DownKbps, profile.UpKbps, profile.CpuSlowdown);

    private HeadlineRow[] Headline(RunSummary summary, PublishedFigures figures) =>
        catalog.All.Select(framework => new HeadlineRow(framework.Id,
            figures.Headline(framework.Id, Route.Items.Path, summary.Bytes(framework.Id, Route.Items.Path, "cold").Median, FigureUnit.Bytes),
            figures.Headline(framework.Id, Route.Items.Path, summary.FirstClick(framework.Id, Route.Items.Path, "cold").Median, FigureUnit.Milliseconds),
            figures.Headline(framework.Id, Route.Items.Path, summary.Fcp(framework.Id, Route.Items.Path).Median, FigureUnit.Milliseconds)))
        .ToArray();

    private static ParityFacts Parity(RunSummary summary, PublishedFigures figures)
    {
        var parity = summary.Parity;
        return new ParityFacts(
            figures.Of(parity?.Frameworks.Values.FirstOrDefault()?.Count, FigureUnit.Count),
            figures.Of(parity?.Differences.Count, FigureUnit.Count),
            figures.Answer(parity?.Passed));
    }

    private BytesRow[] Bytes(RunSummary summary, PublishedFigures figures) =>
        catalog.All.Select(framework => new BytesRow(framework.Id,
            Route.All.Select(route => new BytesRoute(route.Path,
                figures.Of(summary.Bytes(framework.Id, route.Path, "cold").Median, FigureUnit.Bytes),
                figures.Of(summary.Bytes(framework.Id, route.Path, "warm").Median, FigureUnit.Bytes),
                figures.Text(summary.EncodingMix(framework.Id, route.Path)))).ToArray(),
            figures.Text(summary.Protocols(framework.Id))))
        .ToArray();

    private ClickRow[] FirstClick(RunSummary summary, PublishedFigures figures) =>
        catalog.All.Select(framework => new ClickRow(framework.Id,
            Route.All.Select(route =>
            {
                var click = summary.FirstClick(framework.Id, route.Path, "cold");
                return new ClickRoute(route.Path,
                    figures.Of(click.Median, FigureUnit.Milliseconds),
                    figures.Of(click.P95, FigureUnit.Milliseconds),
                    figures.Of(summary.Fcp(framework.Id, route.Path).Median, FigureUnit.Milliseconds),
                    figures.Of(summary.Lcp(framework.Id, route.Path).Median, FigureUnit.Milliseconds),
                    figures.Of(summary.FirstClick(framework.Id, route.Path, "warm").Median, FigureUnit.Milliseconds));
            }).ToArray()))
        .ToArray();

    private LatencyTable[] Latency(RunSummary summary, PublishedFigures figures) =>
        new[] { NetworkProfile.Weak4G, NetworkProfile.Unthrottled }.Select(profile => new LatencyTable(Profile(profile),
            _gestures.Select(gesture => new LatencyRow(gesture,
                catalog.All.Select(framework =>
                {
                    var latency = summary.Latency(framework.Id, gesture, profile.Name);
                    return new LatencyCell(framework.Id, figures.Of(latency.Median, FigureUnit.Milliseconds), figures.Of(latency.P95, FigureUnit.Milliseconds));
                }).ToArray())).ToArray()))
        .ToArray();

    private MemoryTables Memory(RunSummary summary, PublishedFigures figures)
    {
        var labels = summary.IsEmpty
            ? PendingHeapLabels
            : catalog.All.SelectMany(framework => summary.HeapLabels(framework.Id)).Distinct().ToArray();
        var counts = summary.IsEmpty ? PendingSessionCounts : summary.SessionCounts;
        return new MemoryTables(
            labels.Select(label => new HeapRow(label,
                catalog.All.Select(framework => new FrameworkFigure(framework.Id, figures.Of(summary.Heap(framework.Id, label).Median, FigureUnit.Bytes))).ToArray())).ToArray(),
            counts.Select(count => new SessionRow(count,
                catalog.All.Select(framework => new FrameworkFigure(framework.Id, figures.Of(summary.SessionBytes(framework.Id, count).Median, FigureUnit.Bytes))).ToArray())).ToArray());
    }

    private ContextRow[] Context(RunSummary summary, PublishedFigures figures) =>
        catalog.All.Select(framework =>
        {
            var facts = summary.Facts(framework.Id);
            return new ContextRow(framework.Id,
                figures.Of(facts?.PublishedBytes, FigureUnit.Bytes),
                figures.Of(facts?.CodeLines, FigureUnit.Count),
                figures.Of(facts?.BuildSeconds, FigureUnit.Seconds),
                figures.Answer(summary.OfflineWorks(framework.Id)),
                figures.Of(summary.IsEmpty ? null : summary.CountedRounds(framework.Id), FigureUnit.Count),
                figures.Of(summary.IsEmpty ? null : summary.FailedRounds(framework.Id), FigureUnit.Count),
                figures.Of(summary.IsEmpty ? null : summary.FailedLoads(framework.Id), FigureUnit.Count));
        }).ToArray();
}
