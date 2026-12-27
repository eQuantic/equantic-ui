using BenchBoard.Harness.Editors.Results;
using BenchBoard.Harness.Editors.Scenarios;
using BenchBoard.Harness.Frameworks;

namespace BenchBoard.Harness.Editors;

/// <summary>One editor's part of one round: every measurement of benchmarks/editors/README.md.</summary>
public sealed class EditorRoundRunner(EditorBrowser browser, EditorPlan plan, IReadOnlyDictionary<string, EditorFile> files)
{
    public static readonly string[] Opened = ["1000", "20000", "100000"];
    public static readonly string[] TypedIn = ["1000", "20000", "100000", "long-line", "chinese"];
    public const string Scrolled = "100000";
    public const string Bulk = "20000";
    public const string Kept = "20000";

    public async Task<EditorRound> RunAsync(int round, int position, ServedApp editor)
    {
        var openings = new List<OpeningResult>();
        var slow = new OpeningScenario(browser, NetworkProfile.Weak4G, "cold", "warm");
        var unthrottled = new OpeningScenario(browser, NetworkProfile.Unthrottled, "cold");
        foreach (var opening in new[] { slow, unthrottled })
        foreach (var document in Opened)
            openings.AddRange(await opening.RunAsync(editor, files[document]));

        var typing = new TypingScenario(browser, plan.Texts);
        var typings = new List<TypingResult>();
        foreach (var document in TypedIn) typings.Add(await typing.RunAsync(editor, files[document]));

        return new EditorRound(round, editor.Id, position, round == 1, openings, typings,
            [await new ScrollScenario(browser).RunAsync(editor, files[Scrolled])],
            await new BulkScenario(browser).RunAsync(editor, files[Bulk]),
            await new EditorHeapScenario(browser).RunAsync(editor, files[Kept]));
    }
}
