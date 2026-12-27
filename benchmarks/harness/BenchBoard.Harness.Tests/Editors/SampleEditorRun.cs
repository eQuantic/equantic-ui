using BenchBoard.Harness.Editors;
using BenchBoard.Harness.Editors.Results;
using BenchBoard.Harness.Editors.Scenarios;
using BenchBoard.Harness.Frameworks;
using BenchBoard.Harness.Results;

namespace BenchBoard.Harness.Tests.Editors;

/// <summary>
/// A run of the editors as the harness would have written it: a warm-up round, far from the others so that counting it would
/// show, and two counted ones. The numbers are invented and only ever stand in for what a run measures.
/// </summary>
public sealed class SampleEditorRun
{
    /// <summary>How each editor's figures stand to one another: CodeMirror's are the least, and Monaco's the most.</summary>
    private static readonly Dictionary<string, double> Scales = new() { ["equantic-ui"] = 2, ["monaco"] = 3, ["codemirror"] = 1 };

    public EditorRunData Data { get; }

    /// <param name="edit">Changes a counted round before it is in the run.</param>
    /// <param name="setup">The labelled setup, or null for the main one.</param>
    public SampleEditorRun(Func<EditorRound, EditorRound>? edit = null, string? setup = null)
    {
        var editors = new EditorCatalog().All;
        var at = new DateTimeOffset(2026, 12, 31, 12, 0, 0, TimeSpan.Zero);
        var metadata = new RunMetadata("20261231-120000-abcdef12", at, at.AddHours(1), "abcdef1234567890", null, false, 3, 3, 20260101,
            editors.Select(editor => editor.Id).ToArray(), new Dictionary<string, IReadOnlyList<string>>());
        var environment = new EnvironmentInfo("Ubuntu 24.04", "Sample CPU", 4, 16L * 1024 * 1024 * 1024, "10.0.301", ".NET 10.0.9",
            "Chromium 159", "1.65.2", "2.3.0", "0.3.0-preview.99", "cloc 2.04", "GitHub-hosted runner (Linux X64)");
        var states = new Dictionary<string, string> { ["1000: opened"] = "lines=1000", ["1000: typed"] = "lines=1000" };
        var parity = new EditorParityResult(editors.ToDictionary(editor => editor.Id, _ => (IReadOnlyDictionary<string, string>)states), []);
        var facts = new EditorRunFacts(setup, editors.Select(editor => new EditorFacts(editor.Id, $"version of {editor.Id}")).ToArray());
        var rounds = editors.SelectMany(editor => new[]
        {
            Round(editor.Id, 1, 1_000 * Scales[editor.Id]),
            (edit ?? (round => round))(Round(editor.Id, 2, Scales[editor.Id])),
            (edit ?? (round => round))(Round(editor.Id, 3, Scales[editor.Id])),
        }).ToArray();
        Data = new EditorRunData(metadata, facts, parity, environment, rounds);
    }

    /// <summary>Writes this run's raw JSON the way a run does.</summary>
    public RunFolder WriteTo(string results)
    {
        var folder = new RunFolder(Path.Combine(results, Data.Metadata.RunId));
        folder.WriteRun(Data.Metadata);
        var json = new Json();
        json.Write(folder.ParityFile, Data.Parity);
        json.Write(folder.EnvironmentFile, Data.Environment);
        json.Write(folder.FactsFile, Data.Facts);
        foreach (var round in Data.Rounds) folder.WriteRound(round.Round, round.Editor, round);
        return folder;
    }

    private static EditorRound Round(string editor, int round, double scale)
    {
        OpeningResult Open(string document, string profile, string cache) =>
            new(document, profile, cache, (long)(100_000 * scale), 100 * scale, 200 * scale, [], null);
        return new EditorRound(round, editor, 1, round == 1,
            [
                .. EditorRoundRunner.Opened.SelectMany(document => new[] { "cold", "warm" }.Select(cache => Open(document, NetworkProfile.Weak4G.Name, cache))),
                .. EditorRoundRunner.Opened.Select(document => Open(document, NetworkProfile.Unthrottled.Name, "cold")),
            ],
            EditorRoundRunner.TypedIn.Select(document => new TypingResult(document, [10 * scale, 11 * scale, 12 * scale], [scale], null)).ToArray(),
            [new ScrollResult(EditorRoundRunner.Scrolled, [16.7, 16.7, 16.7, 20 * scale], (int)scale, null)],
            BulkScenario.Gestures.Select(gesture => new BulkResult(gesture, [30 * scale], null)).ToArray(),
            [new HeapResult(EditorHeapScenario.Open, (long)(5_000_000 * scale), null), new HeapResult(EditorHeapScenario.Closed, (long)(1_000_000 * scale), null)]);
    }
}
