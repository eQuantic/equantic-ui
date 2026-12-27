using BenchBoard.Harness.Editors.Results;
using BenchBoard.Harness.Editors.Scenarios;
using BenchBoard.Harness.Frameworks;

namespace BenchBoard.Harness.Editors;

/// <summary>
/// The check that runs before anything is measured. Every gesture is done in each editor over each document, and what the
/// page then says it holds is compared with what the gesture means, worked out from the file (<see cref="EditorFile"/>).
/// What the pages show as the file opens is compared between them. One difference ends the run.
/// </summary>
public sealed class EditorParity(EditorBrowser browser, IReadOnlyList<EditorFile> files)
{
    private const string Reference = "the file";

    private readonly Dictionary<string, Dictionary<string, string>> _states = [];
    private readonly List<string> _differences = [];

    public async Task<EditorParityResult> RunAsync(IReadOnlyList<ServedApp> editors)
    {
        foreach (var file in files)
        {
            var views = new List<(ServedApp Editor, EditorView View)>();
            foreach (var editor in editors)
            {
                _states.TryAdd(editor.Id, []);
                await StepsAsync(editor, file, "a line typed and the last one", async page =>
                {
                    views.Add((editor, await page.ViewAsync()));
                    Compare(editor, file, "opened", file.Opened, await page.ReadAsync());
                    await page.ToTheMiddleAsync();
                    Compare(editor, file, "middle", file.AtTheMiddle, await page.ReadAsync());
                    await page.TypeAsync(EditorFile.Typed);
                    Compare(editor, file, "typed", file.WithTheText, await page.ReadAsync());
                });
                await StepsAsync(editor, file, "the hundred carets and the replace", async page =>
                {
                    await page.ToACaretOnAHundredLinesAsync();
                    Compare(editor, file, "carets", file.WithCarets, await page.ReadAsync());
                    await page.TypeAsync(EditorFile.TypedAtEveryCaret, BulkScenario.CaretsSeen);
                    Compare(editor, file, "carets typed", file.WithCaretsTyped, await page.ReadAsync());
                    await page.PressAsync("undo", null, EditorFile.TypedAtEveryCaret);
                    Compare(editor, file, "carets undone", file.WithCarets, await page.ReadAsync());
                    await page.PressAsync("replace", @"\bamount\b", @"\bvalue\b");
                    Compare(editor, file, "replaced", file.Replaced, await page.ReadAsync(), textOnly: true);
                    await page.PressAsync("undo", @"\bvalue\b", @"\bamount\b");
                    Compare(editor, file, "replace undone", file.Opened, await page.ReadAsync(), textOnly: true);
                    await page.ToTheEndAsync();
                    Compare(editor, file, "end", file.AtTheEnd, await page.ReadAsync());
                });
            }

            CompareViews(file, views);
        }

        await CompareScrollsAsync(editors, files.Single(file => file.Name == EditorRoundRunner.Scrolled));
        return new EditorParityResult(_states.ToDictionary(editor => editor.Key, editor => (IReadOnlyDictionary<string, string>)editor.Value), _differences);
    }

    private async Task StepsAsync(ServedApp editor, EditorFile file, string what, Func<DrivenEditor, Task> steps)
    {
        try
        {
            await browser.WithAsync(editor, file, async page =>
            {
                await steps(page);
                foreach (var error in page.PageErrors) _differences.Add($"{editor.Id} over {file.Name}: the page threw '{error.Split('\n')[0]}'");
                foreach (var request in page.Requests.Where(request => request.Status >= 400 || request.Protocol != "h2"))
                    _differences.Add($"{editor.Id} over {file.Name}: {request.Url} was answered with {request.Status} over {request.Protocol}");
                return true;
            });
        }
        catch (Exception error)
        {
            _differences.Add($"{editor.Id} over {file.Name}, {what}: {error.Message.Split('\n')[0]}");
        }
    }

    private void Compare(ServedApp editor, EditorFile file, string gesture, EditorState expected, EditorState read, bool textOnly = false)
    {
        _states[editor.Id][$"{file.Name}: {gesture}"] = read.ToString();
        if (textOnly ? read.HasTheTextOf(expected) : read == expected) return;
        _differences.Add($"{editor.Id} differs from {Reference} at '{file.Name}: {gesture}': it has '{read}' and not '{expected}'");
    }

    private void CompareViews(EditorFile file, IReadOnlyList<(ServedApp Editor, EditorView View)> views)
    {
        foreach (var (editor, view) in views)
        {
            var (reference, first) = views[0];
            if (view.Texts.Count == 0 || view.Texts[0] != file.First)
                _differences.Add($"{editor.Id} opens {file.Name} on '{view.Texts.FirstOrDefault()}' and not on its first line");
            if (Math.Abs(view.LineHeight - first.LineHeight) > 0.01)
                _differences.Add($"{editor.Id} draws a line {view.LineHeight} px tall and {reference.Id} {first.LineHeight}");
            if (Math.Abs(view.Texts.Count - first.Texts.Count) > 1)
                _differences.Add($"{editor.Id} shows {view.Texts.Count} whole lines of {file.Name} and {reference.Id} {first.Texts.Count}");
        }
    }

    /// <summary>The scroll has to take the three to the same place, give or take a hundredth of the way, or one of them had more to draw.</summary>
    private async Task CompareScrollsAsync(IReadOnlyList<ServedApp> editors, EditorFile file)
    {
        (string Editor, double At)? reference = null;
        foreach (var editor in editors)
        {
            await StepsAsync(editor, file, "the wheel", async page =>
            {
                await page.ScrollAsync(ScrollScenario.Distance, ScrollScenario.PixelsPerSecond);
                var lineHeight = (await page.ViewAsync()).LineHeight;
                var at = await page.PositionAsync() / lineHeight;
                _states[editor.Id][$"{file.Name}: wheel"] = $"line {at:0.0} at the top";
                reference ??= (editor.Id, at);
                if (Math.Abs(at - reference.Value.At) * lineHeight > ScrollScenario.Tolerance)
                    _differences.Add($"{editor.Id} differs from {reference.Value.Editor} at '{file.Name}: wheel': line {at:0.0} is at the top and not {reference.Value.At:0.0}");
            });
        }
    }
}
