using BenchBoard.Harness.Editors;
using BenchBoard.Harness.Editors.Reporting;
using BenchBoard.Harness.Editors.Results;
using BenchBoard.Harness.Reporting;
using BenchBoard.Harness.Reporting.Published;
using BenchBoard.Harness.Results;

namespace BenchBoard.Harness.Tests.Editors;

public sealed class EditorReportTests
{
    private const string TypedLabel = "A key shown, median: 1,000 lines";

    private readonly EditorReportBuilder _builder = new(new EditorCatalog());
    private readonly EditorReportMarkdown _markdown = new();

    [Fact]
    public void TheLeastOfARowIsMarkedWhoeverHasIt()
    {
        var report = Build(new SampleEditorRun().Data);

        var least = Assert.Single(Row(report, TypedLabel).Figures, figure => figure.Least);
        Assert.Equal("codemirror", least.Editor);
        // The median over the counted rounds. The warm-up is a thousand times that.
        Assert.Equal(11, least.Value.Value);
        Assert.Contains($"| {TypedLabel} | 22.0 ms | 33.0 ms | **11.0 ms** |", _markdown.Render(report, []));
        var codemirror = report.Editors.Single(editor => editor.Id == "codemirror");
        Assert.Equal(report.Tables.SelectMany(table => table.Rows).Count(row => row.Figures.Any(figure => figure is { Editor: "codemirror", Least: true })), codemirror.Least.Value);
    }

    [Fact]
    public void FiguresThatReadAlikeAreATieAndNoneIsMarkedWhenTheThreeAre()
    {
        // 11.04 and 11.01 are both written as 11.0 ms.
        var two = Build(new SampleEditorRun(round => Typing(round, round.Editor switch { "equantic-ui" => 11.04, "monaco" => 30, _ => 11.01 })).Data);
        var three = Build(new SampleEditorRun(round => Typing(round, round.Editor switch { "equantic-ui" => 11.04, "monaco" => 11.02, _ => 11.01 })).Data);

        Assert.Equal(["equantic-ui", "codemirror"], Row(two, TypedLabel).Figures.Where(figure => figure.Least).Select(figure => figure.Editor));
        Assert.DoesNotContain(Row(three, TypedLabel).Figures, figure => figure.Least);
    }

    [Fact]
    public void AFailedMeasurementIsCountedAndGivesNoFigure()
    {
        var once = Build(new SampleEditorRun(round => round is { Editor: "monaco", Round: 2 } ? Failed(round) : round).Data);
        var always = Build(new SampleEditorRun(round => round.Editor == "monaco" ? Failed(round) : round).Data);

        Assert.Contains($"| {TypedLabel} | 22.0 ms | 33.0 ms (1 of 2 failed) | **11.0 ms** |", _markdown.Render(once, []));
        Assert.Contains($"| {TypedLabel} | 22.0 ms | failed (2 of 2) | **11.0 ms** |", _markdown.Render(always, []));
    }

    [Fact]
    public void AReportOfNoRunHasNoNumber()
    {
        var report = Build(null);

        Assert.Equal(FigureState.Pending, report.State);
        Assert.All(report.Tables.SelectMany(table => table.Rows).SelectMany(row => row.Figures), figure => Assert.Equal(new Figure(FigureState.Pending, null, figure.Value.Unit), figure.Value));
        Assert.Contains("No run has been published yet", _markdown.Render(report, []));
    }

    [Fact]
    public void AReportOfTheLabelledSetupSaysSoAboveItsFigures()
    {
        var report = _markdown.Render(Build(new SampleEditorRun(setup: "defaults").Data), []);

        Assert.InRange(report.IndexOf("**This is the `defaults` setup", StringComparison.Ordinal), 0, report.IndexOf("## This run", StringComparison.Ordinal));
    }

    [Fact]
    public void APublishedRunIsReadBackFromItsFolderAndListed()
    {
        using var scope = new RunScope();
        var folder = new SampleEditorRun().WriteTo(Path.Combine(scope.Path, "benchmarks", "editors", "results"));
        var publisher = new EditorReportPublisher(scope.Path, new EditorCatalog());

        publisher.WriteRunReport(folder);
        publisher.Publish(folder);

        var published = File.ReadAllText(Path.Combine(scope.Path, "benchmarks", "editors", "REPORT.md"));
        Assert.Contains($"| {TypedLabel} | 22.0 ms | 33.0 ms | **11.0 ms** |", published);
        Assert.Contains("| Monaco | version of monaco |", published);
        Assert.Contains("[`results/20261231-120000-abcdef12`](results/20261231-120000-abcdef12/)", published);
        Assert.Contains("\"folder\": \"results/20261231-120000-abcdef12\"", File.ReadAllText(Path.Combine(scope.Path, "benchmarks", "editors", "REPORT.json")));
        Assert.True(File.Exists(folder.ReportFile));
    }

    /// <summary>The two files are the writer's output for the latest published run, or for none, and never edited by hand.</summary>
    [Fact]
    public void WhatIsCommittedIsWhatTheWriterWritesForThePublishedStateOfTheRepository()
    {
        var root = new RepositoryRoot().Path;
        var editors = Path.Combine(root, "benchmarks", "editors");
        using var scope = new RunScope();
        var copy = Path.Combine(scope.Path, "benchmarks", "editors");
        Directory.CreateDirectory(copy);
        var results = Path.Combine(editors, "results");
        var published = Directory.Exists(results)
            ? Directory.GetDirectories(results).Where(folder => File.Exists(new RunFolder(folder).RunFile)).Order().LastOrDefault()
            : null;
        var publisher = new EditorReportPublisher(scope.Path, new EditorCatalog());
        if (published is null)
        {
            publisher.WritePending();
        }
        else
        {
            foreach (var file in Directory.GetFiles(results, "*", SearchOption.AllDirectories))
            {
                var to = Path.Combine(copy, Path.GetRelativePath(editors, file));
                Directory.CreateDirectory(Path.GetDirectoryName(to)!);
                File.Copy(file, to);
            }

            publisher.Publish(new RunFolder(Path.Combine(copy, Path.GetRelativePath(editors, published))));
        }

        foreach (var file in new[] { "REPORT.md", "REPORT.json" })
            Assert.Equal(File.ReadAllText(Path.Combine(copy, file)), File.ReadAllText(Path.Combine(editors, file)));
    }

    private EditorReport Build(EditorRunData? data) => _builder.Build(data, data is null ? null : "results/x");

    private static EditorReportRow Row(EditorReport report, string label) =>
        report.Tables.SelectMany(table => table.Rows).Single(row => row.Label == label);

    private static EditorRound Typing(EditorRound round, double ms) =>
        round with { Typings = round.Typings.Select(typed => typed with { ShownMs = [ms] }).ToArray() };

    private static EditorRound Failed(EditorRound round) =>
        round with { Typings = round.Typings.Select(typed => new TypingResult(typed.Document, [], [], "a key was not shown")).ToArray() };
}
