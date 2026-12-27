using BenchBoard.Harness.Frameworks;
using BenchBoard.Harness.Results;

namespace BenchBoard.Harness.Tests;

/// <summary>
/// A run as the harness would have written it, with every figure the report asks for present: three
/// frameworks, a warm-up round and two counted ones, and one round that failed. The numbers are invented and
/// only ever stand in for what a run measures.
/// </summary>
public sealed class SampleRun
{
    public RunData Data { get; }

    public SampleRun(bool quick = false)
    {
        var frameworks = new FrameworkCatalog().All;
        var metadata = new RunMetadata("20261231-120000-abcdef12", new DateTimeOffset(2026, 12, 31, 12, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 31, 13, 0, 0, TimeSpan.Zero), "abcdef1234567890", "v0.2.0-preview.99", quick, 3, 1, 20260101,
            frameworks.Select(framework => framework.Id).ToArray(), new Dictionary<string, IReadOnlyList<string>>());
        var environment = new EnvironmentInfo("Ubuntu 24.04", "Sample CPU", 4, 16L * 1024 * 1024 * 1024, "10.0.301", ".NET 10.0.9",
            "Chromium 159", "1.65.2", "2.3.0", "0.2.0-preview.99", "cloc 2.04", "GitHub-hosted runner (Linux X64)");
        var rounds = new List<RoundResult>();
        foreach (var framework in frameworks)
        {
            rounds.Add(Round(framework, 1, warmUp: true, scale: 10));
            rounds.Add(Round(framework, 2, warmUp: false, scale: 1));
            rounds.Add(Round(framework, 3, warmUp: false, scale: 2));
        }

        rounds.Add(new RoundResult(3, "equantic-ui", 1, false, "the browser crashed", [], [], [], [], null));
        var screenshots = frameworks.SelectMany(framework => Route.All.Select(route => $"{framework.Id}-{route.Name}.png")).ToArray();
        var parity = new ParityResult(frameworks.ToDictionary(framework => framework.Id, _ => (IReadOnlyList<ParityStepResult>)[new ParityStepResult("items: loaded", "00", 3, [])]), []);
        var facts = frameworks.Select((framework, index) => new AppFacts(framework.Id, 1_000_000 * (index + 1), 100 * (index + 1), 30.0 + index)).ToArray();
        Data = new RunData(metadata, parity, environment, facts, rounds, screenshots);
    }

    /// <summary>Writes this run's raw JSON into a repository-shaped folder, the way a run does, with a README to fill.</summary>
    public RunFolder WriteTo(string repository)
    {
        File.WriteAllText(Path.Combine(repository, "README.md"), $"# eQuantic.UI\n\n## Benchmarks\n\n{BenchBoard.Harness.Reporting.ReadmeSummary.Open}\nold\n{BenchBoard.Harness.Reporting.ReadmeSummary.Close}\n\nMore.\n");
        var folder = new RunFolder(Path.Combine(repository, "benchmarks", "results", Data.Metadata.RunId));
        folder.WriteRun(Data.Metadata);
        var json = new Json();
        json.Write(folder.ParityFile, Data.Parity);
        json.Write(folder.EnvironmentFile, Data.Environment);
        json.Write(folder.FactsFile, Data.Facts);
        foreach (var round in Data.Rounds.Where(round => round.Error is null)) folder.WriteRound(round.Round, round.Framework, round);
        Directory.CreateDirectory(folder.Screenshots);
        foreach (var name in Data.Screenshots) File.WriteAllBytes(Path.Combine(folder.Screenshots, name), []);
        return folder;
    }

    private static RoundResult Round(Framework framework, int round, bool warmUp, double scale)
    {
        var loads = new List<LoadResult>();
        foreach (var route in Route.All)
        {
            foreach (var cache in new[] { "cold", "warm" })
            {
                var requests = new List<RequestRecord>
                {
                    new($"https://{framework.Host}/", 200, null, "h2", 4_000, "Document"),
                    new($"https://{framework.Host}/app.js", 200, "br", "h2", 60_000, "Script"),
                    new($"https://{framework.Host}/app.css", 200, "gzip", "h2", 2_000, "Stylesheet"),
                };
                loads.Add(new LoadResult(route.Path, cache, "weak-4g", (long)(66_000 * scale), 0, 400 * scale, 800 * scale, 1_500 * scale, requests, null));
            }
        }

        var interactions = new List<InteractionResult>();
        foreach (var profile in new[] { "weak-4g", "unthrottled" })
        {
            foreach (var gesture in new[] { "toggle", "filter typing", "route change", "sort 1,000 rows", "inline edit", "form submit" })
            {
                interactions.Add(new InteractionResult(gesture, profile, [10 * scale, 20 * scale, 30 * scale, 40 * scale, 50 * scale], null));
            }
        }

        var heaps = new[] { "after loading /", "after loading /grid", "after loading /form", "after 10 rounds of navigating the three routes" }
            .Select(label => new HeapResult(label, (long)(5_000_000 * scale), null)).ToArray();
        var sessions = new[] { 1, 10, 50 }.Select(count => new SessionResult(count, 100_000_000, 100_000_000 + count * 200_000L, null)).ToArray();
        return new RoundResult(round, framework.Id, 1, warmUp, null, loads, interactions, heaps, sessions, new OfflineResult(framework.Id != "blazor-server", null));
    }
}
