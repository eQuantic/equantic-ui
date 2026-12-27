using BenchBoard.Harness.Editors.Results;
using BenchBoard.Harness.Frameworks;

namespace BenchBoard.Harness.Editors.Scenarios;

/// <summary>A hundred carets that type, every match replaced, the undo of each, and the jump to the last line.</summary>
public sealed class BulkScenario(EditorBrowser browser)
{
    public const string Carets = "a key at 100 carets";
    public const string CaretsUndone = "the undo of what 100 carets typed";
    public const string Replaced = "every match replaced";
    public const string ReplacedUndone = "the undo of that";
    public const string LastLine = "the jump to the last line";

    /// <summary>In how many places a key at a hundred carets has to be seen. More than twenty of them are in view.</summary>
    public const int CaretsSeen = 20;

    /// <summary>The gestures, in the order they are done.</summary>
    public static readonly string[] Gestures = [Carets, CaretsUndone, Replaced, ReplacedUndone, LastLine];

    public async Task<IReadOnlyList<BulkResult>> RunAsync(ServedApp editor, EditorFile file)
    {
        var results = new List<BulkResult>();
        try
        {
            return await browser.WithAsync(editor, file, async page =>
            {
                await page.ToACaretOnAHundredLinesAsync();
                results.Add(new BulkResult(Carets, (await page.TypeAsync(EditorFile.TypedAtEveryCaret, CaretsSeen)).ShownMs, null));
                results.Add(await OneAsync(CaretsUndone, page.PressAsync("undo", null, EditorFile.TypedAtEveryCaret)));
                results.Add(await OneAsync(Replaced, page.PressAsync("replace", @"\bamount\b", @"\bvalue\b")));
                results.Add(await OneAsync(ReplacedUndone, page.PressAsync("undo", @"\bvalue\b", @"\bamount\b")));
                results.Add(await OneAsync(LastLine, page.ToTheEndAsync()));
                return results;
            });
        }
        catch (Exception error)
        {
            // Each gesture starts from what the one before it left, so what follows the one that failed was not done.
            return [.. results, .. Gestures.Skip(results.Count).Select(gesture => new BulkResult(gesture, [], error.Message))];
        }
    }

    private static async Task<BulkResult> OneAsync(string gesture, Task<double> pressed) => new(gesture, [await pressed], null);
}
