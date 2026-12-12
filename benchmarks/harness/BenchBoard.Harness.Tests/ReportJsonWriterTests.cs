using System.Text.Json;
using BenchBoard.Harness.Frameworks;
using BenchBoard.Harness.Reporting;
using BenchBoard.Harness.Results;

namespace BenchBoard.Harness.Tests;

public sealed class ReportJsonWriterTests
{
    private readonly FrameworkCatalog _catalog = new();

    /// <summary>Every <c>state</c> the file holds, at any depth: one per figure, fact and verdict, and the file's own.</summary>
    private static IReadOnlyList<string> States(string json)
    {
        var states = new List<string>();
        void Walk(JsonElement element)
        {
            if (element.ValueKind == JsonValueKind.Object)
            {
                foreach (var property in element.EnumerateObject())
                {
                    if (property.Name == "state") states.Add(property.Value.GetString()!);
                    Walk(property.Value);
                }
            }
            else if (element.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in element.EnumerateArray()) Walk(item);
            }
        }

        using var document = JsonDocument.Parse(json);
        Walk(document.RootElement);
        return states;
    }

    private static JsonElement Headline(JsonElement root, string framework) =>
        root.GetProperty("headline").EnumerateArray().Single(row => row.GetProperty("framework").GetString() == framework);

    [Fact]
    public void TheFileOfNoRunIsPendingEverywhereAndHoldsNoNumber()
    {
        var json = new ReportJsonWriter(_catalog).Render(RunSummary.Empty, null);

        var states = States(json);
        // The file's own state, and one per value of every table: none of them missing, failed or measured.
        Assert.True(states.Count > 100, $"Only {states.Count} states were written.");
        Assert.All(states, state => Assert.Equal("pending", state));
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        Assert.Equal(JsonValueKind.Null, root.GetProperty("run").GetProperty("id").ValueKind);
        Assert.Equal(JsonValueKind.Null, Headline(root, "equantic-ui").GetProperty("bytes").GetProperty("value").ValueKind);
        Assert.Equal("bytes", Headline(root, "equantic-ui").GetProperty("bytes").GetProperty("unit").GetString());
        // The method is stated before any run: the profile in words and the three frameworks by name.
        Assert.Equal(NetworkProfile.Weak4G.Description, root.GetProperty("profile").GetProperty("description").GetString());
        Assert.Equal(_catalog.All.Select(framework => framework.Name), root.GetProperty("frameworks").EnumerateArray().Select(framework => framework.GetProperty("name").GetString()));
    }

    [Fact]
    public void APublishedSampleRunFillsEveryValueWithItsRawFigureAndUnit()
    {
        using var scope = new RunScope();
        var folder = new SampleRun().WriteTo(scope.Path);

        new ReportPublisher(scope.Path, _catalog).Publish(folder);

        var json = File.ReadAllText(Path.Combine(scope.Path, "benchmarks", "REPORT.json"));
        Assert.All(States(json), state => Assert.Equal("measured", state));
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        // The median of 66,000 and 132,000 bytes and of 1,500 and 3,000 ms: the two counted rounds, scaled by 1 and 2.
        var headline = Headline(root, "equantic-ui");
        Assert.Equal(99_000, headline.GetProperty("bytes").GetProperty("value").GetDouble());
        Assert.Equal(2_250, headline.GetProperty("firstClick").GetProperty("value").GetDouble());
        Assert.Equal("milliseconds", headline.GetProperty("firstClick").GetProperty("unit").GetString());
        // The first paint of the same cold loads of /: the median of 400 and 800 ms.
        Assert.Equal(600, headline.GetProperty("firstPaint").GetProperty("value").GetDouble());
        Assert.Equal("milliseconds", headline.GetProperty("firstPaint").GetProperty("unit").GetString());
        var run = root.GetProperty("run");
        Assert.Equal("20261231-120000-abcdef12", run.GetProperty("id").GetString());
        Assert.Equal("abcdef1234567890", run.GetProperty("commit").GetString());
        Assert.Equal("v0.2.0-preview.99", run.GetProperty("release").GetString());
        Assert.Equal("results/20261231-120000-abcdef12", run.GetProperty("folder").GetString());
        Assert.Contains("br 1, gzip 1, none 1", json);
        Assert.Contains("\"after loading /grid\"", json);
    }

    [Fact]
    public void ARunsOwnFolderHoldsItsJsonBesideItsMarkdown()
    {
        using var scope = new RunScope();
        var folder = new SampleRun(quick: true).WriteTo(scope.Path);

        new ReportPublisher(scope.Path, _catalog).WriteRunReport(folder);

        var json = File.ReadAllText(folder.ReportJsonFile);
        Assert.Equal(new ReportJsonWriter(_catalog).Render(new RunSummary(folder.Load()), "results/20261231-120000-abcdef12"), json);
        Assert.False(File.Exists(Path.Combine(scope.Path, "benchmarks", "REPORT.json")), "A run's own report is not the published one.");
    }

    [Fact]
    public void AHeadlineWhoseLoadsAllFailedIsFailedWithItsCountAndNeverMissing()
    {
        var data = new SampleRun().Data;
        var rounds = data.Rounds.Select(round => round.Framework != "blazor-server" ? round : round with
        {
            Loads = round.Loads.Select(load => load.Route == "/" && load.Cache == "cold" ? load with { Error = "timeout", Bytes = 0, FirstClickMs = null } : load).ToArray(),
        }).ToArray();

        var json = new ReportJsonWriter(_catalog).Render(new RunSummary(data with { Rounds = rounds }), null);

        using var document = JsonDocument.Parse(json);
        foreach (var figure in new[] { "bytes", "firstClick", "firstPaint" })
        {
            var failed = Headline(document.RootElement, "blazor-server").GetProperty(figure);
            Assert.Equal("failed", failed.GetProperty("state").GetString());
            Assert.Equal(JsonValueKind.Null, failed.GetProperty("value").ValueKind);
            Assert.Equal(2, failed.GetProperty("failed").GetInt32());
            Assert.Equal(2, failed.GetProperty("of").GetInt32());
        }

        Assert.Equal(99_000, Headline(document.RootElement, "equantic-ui").GetProperty("bytes").GetProperty("value").GetDouble());
    }

    [Fact]
    public void AFigureNoRoundProducedIsMissingAndNeverPendingOrZero()
    {
        var data = new SampleRun().Data;
        var json = new ReportJsonWriter(_catalog).Render(new RunSummary(data with { Facts = [] }), null);

        using var document = JsonDocument.Parse(json);
        var context = document.RootElement.GetProperty("context").EnumerateArray().First();
        Assert.Equal("missing", context.GetProperty("publishedBytes").GetProperty("state").GetString());
        Assert.Equal(JsonValueKind.Null, context.GetProperty("publishedBytes").GetProperty("value").ValueKind);
    }

    [Fact]
    public void WhatIsCommittedIsWhatTheWriterWritesForThePublishedStateOfTheRepository()
    {
        var root = new RepositoryRoot().Path;
        var results = Path.Combine(root, "benchmarks", "results");
        var published = Directory.Exists(results)
            ? Directory.GetDirectories(results).Where(folder => File.Exists(new RunFolder(folder).RunFile)).Order().LastOrDefault()
            : null;
        var expected = published is null
            ? new ReportJsonWriter(_catalog).Render(RunSummary.Empty, null)
            : new ReportJsonWriter(_catalog).Render(new RunSummary(new RunFolder(published).Load()),
                new ReportPublisher(root, _catalog).RawData(new RunFolder(published)));

        // REPORT.json is never edited by hand: it is the writer's output for the latest published run, or for none.
        Assert.Equal(expected, File.ReadAllText(Path.Combine(root, "benchmarks", "REPORT.json")));
    }
}
