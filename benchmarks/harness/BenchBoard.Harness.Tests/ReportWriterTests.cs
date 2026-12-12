using BenchBoard.Harness.Cli;
using BenchBoard.Harness.Frameworks;
using BenchBoard.Harness.Reporting;
using BenchBoard.Harness.Results;

namespace BenchBoard.Harness.Tests;

public sealed class ReportWriterTests
{
    private readonly FrameworkCatalog _catalog = new();

    /// <summary>Writes the sample run's raw JSON into a repository-shaped folder, the way a run does.</summary>
    private RunFolder WriteSample(RunScope scope, bool quick = false)
    {
        File.WriteAllText(Path.Combine(scope.Path, "README.md"), $"# eQuantic.UI\n\n## Benchmarks\n\n{ReadmeSummary.Open}\nold\n{ReadmeSummary.Close}\n\nMore.\n");
        var folder = new RunFolder(Path.Combine(scope.Path, "benchmarks", "results", "20261231-120000-abcdef12"));
        var sample = new SampleRun(quick).Data;
        folder.WriteRun(sample.Metadata);
        var json = new Json();
        json.Write(folder.ParityFile, sample.Parity);
        json.Write(folder.EnvironmentFile, sample.Environment);
        json.Write(folder.FactsFile, sample.Facts);
        foreach (var round in sample.Rounds.Where(round => round.Error is null)) folder.WriteRound(round);
        Directory.CreateDirectory(folder.Screenshots);
        foreach (var name in sample.Screenshots) File.WriteAllBytes(Path.Combine(folder.Screenshots, name), []);
        return folder;
    }

    [Fact]
    public void AReportWithNoRunIsEveryValueAsThePlaceholder()
    {
        var report = new ReportWriter(_catalog).Render(RunSummary.Empty, []);

        Assert.Contains(Placeholder.Token, report);
        Assert.DoesNotContain("no data", report);
        // The headline has a row per framework and a placeholder in each of its two figures.
        foreach (var framework in _catalog.All) Assert.Contains($"| {framework.Name} | {Placeholder.Token} | {Placeholder.Token} |", report);
    }

    [Fact]
    public void ASampleResultFillsEveryPlaceholderAndLeavesNoneBehind()
    {
        using var scope = new RunScope();
        var folder = WriteSample(scope);

        new ReportPublisher(scope.Path, _catalog).Publish(folder);

        var report = File.ReadAllText(Path.Combine(scope.Path, "benchmarks", "REPORT.md"));
        var readme = File.ReadAllText(Path.Combine(scope.Path, "README.md"));
        Assert.DoesNotContain(Placeholder.Token, report);
        Assert.DoesNotContain(Placeholder.Token, readme);
        Assert.DoesNotContain("no data", report);
        // The figures are the sample's: the median of 66,000 bytes and of 1,500 ms, from the two counted rounds
        // that were scaled by 1 and 2 (the warm-up, scaled by 10, and the failed round are not counted).
        Assert.Contains("| eQuantic.UI | 96.7 KB | 2,250 ms |", readme);
        Assert.Contains("[benchmarks/REPORT.md](benchmarks/REPORT.md)", readme);
        Assert.Contains("20261231-120000-abcdef12", report);
        Assert.Contains("v0.2.0-preview.99", report);
        Assert.Contains("br 1, gzip 1, none 1", report);
        Assert.Contains("h2", report);
        Assert.Contains("![eQuantic.UI /grid](screenshots/equantic-ui-grid.png)", report);
    }

    [Fact]
    public void ThePublishedReportListsTheRunsOfTheHistoryButNeverAQuickOne()
    {
        using var scope = new RunScope();
        WriteSample(scope, quick: true);

        var history = new ReportPublisher(scope.Path, _catalog).History();

        Assert.Empty(history);
    }

    [Fact]
    public void AFrameworkWhoseLoadsAllFailedSaysSoInTheHeadlineAndNeverNoData()
    {
        var data = new SampleRun().Data;
        var rounds = data.Rounds.Select(round => round.Framework != "blazor-server" ? round : round with
        {
            Loads = round.Loads.Select(load => load.Route == "/" && load.Cache == "cold" ? load with { Error = "timeout", Bytes = 0, FirstClickMs = null } : load).ToArray(),
        }).ToArray();

        var section = new ReadmeSummary(_catalog).Section(new RunSummary(data with { Rounds = rounds }));

        Assert.Contains("| Blazor Server | failed (2 of 2) | failed (2 of 2) |", section);
        Assert.DoesNotContain("no data", section);
        Assert.Contains("| eQuantic.UI | 96.7 KB | 2,250 ms |", section);
    }

    [Fact]
    public void TheNetworkSentencesComeFromTheProfile()
    {
        var section = new ReadmeSummary(_catalog).Section(RunSummary.Empty);

        Assert.Contains($"weak 4G ({NetworkProfile.Weak4G.Description})", section);
        Assert.Equal("1.6 Mbps down, 750 Kbps up, 150 ms RTT and a 4x slower CPU", NetworkProfile.Weak4G.Description);
    }

    [Fact]
    public void TheLatencyParagraphAndTheEnvironmentTakeTheirNumbersFromTheProfile()
    {
        var report = new ReportWriter(_catalog).Render(RunSummary.Empty, []);
        var data = new SampleRun().Data;
        var environment = new EnvironmentMarkdown().Render(data.Environment!, data.Metadata);

        Assert.Contains($"from the {NetworkProfile.Weak4G.CpuSlowdown}x CPU slowdown, and nothing like the {NetworkProfile.Weak4G.LatencyMs} ms round trip", report);
        Assert.Contains($"| Network profile | weak 4G: {NetworkProfile.Weak4G.Description} |", environment);
    }

    [Fact]
    public void TheLinesOfCodeCountFilesThatExistInsideEachFrameworksOwnApp()
    {
        var apps = Path.Combine(new RepositoryRoot().Path, "benchmarks", "apps");

        foreach (var framework in _catalog.All)
        {
            var folder = framework.Project.Split('/')[0];
            Assert.NotEmpty(framework.Source);
            foreach (var file in framework.Source)
            {
                Assert.StartsWith($"{folder}/", file);
                Assert.True(File.Exists(Path.Combine(apps, file)), $"{framework.Name} counts {file}, which does not exist.");
            }
        }
    }

    [Fact]
    public void TheWarmUpRoundAndAFailedRoundAreNotCounted()
    {
        var summary = new RunSummary(new SampleRun().Data);

        Assert.Equal(2, summary.CountedRounds("equantic-ui"));
        Assert.Equal(1, summary.FailedRounds("equantic-ui"));
        Assert.Equal(2, summary.CountedRounds("blazor-server"));
        Assert.Equal(0, summary.FailedRounds("blazor-server"));
    }

    [Fact]
    public void WhatIsCommittedIsWhatTheWriterWritesForThePublishedStateOfTheRepository()
    {
        var root = new RepositoryRoot().Path;
        var results = Path.Combine(root, "benchmarks", "results");
        var published = Directory.Exists(results)
            ? Directory.GetDirectories(results).Where(folder => File.Exists(new RunFolder(folder).RunFile)).Order().LastOrDefault()
            : null;
        var summary = published is null ? RunSummary.Empty : new RunSummary(new RunFolder(published).Load());
        var history = published is null ? [] : new ReportPublisher(root, _catalog).History();

        var expected = new ReportWriter(_catalog).Render(summary, history);
        var section = new ReadmeSummary(_catalog).Section(summary);
        var committed = File.ReadAllText(Path.Combine(root, "benchmarks", "REPORT.md"));
        var readme = File.ReadAllText(Path.Combine(root, "README.md"));

        // REPORT.md and the README's section are never edited by hand: they are the writer's output for the
        // latest published run, or for no run at all, which is the placeholder everywhere.
        Assert.Equal(expected, committed);
        Assert.Equal(new ReadmeSection().Apply(readme, section), readme);
    }
}
