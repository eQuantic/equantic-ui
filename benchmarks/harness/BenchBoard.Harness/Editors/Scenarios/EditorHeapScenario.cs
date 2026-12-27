using BenchBoard.Harness.Editors.Results;
using BenchBoard.Harness.Frameworks;
using BenchBoard.Harness.Results;

namespace BenchBoard.Harness.Editors.Scenarios;

/// <summary>The page's JS heap with a file open, and after the editor left the page.</summary>
public sealed class EditorHeapScenario(EditorBrowser browser)
{
    public const string Open = "with the file open";
    public const string Closed = "after the editor closed";

    public async Task<IReadOnlyList<HeapResult>> RunAsync(ServedApp editor, EditorFile file)
    {
        try
        {
            // Opened by hand: finding where the lines are drawn would keep that element after the editor let it go.
            await using var context = await browser.NewContextAsync();
            await using var page = await browser.OpenAsync(context, NetworkProfile.Unthrottled, editor, file);
            var open = await page.HeapUsedAsync();
            await page.CloseAsync();
            return [new HeapResult(Open, open, null), new HeapResult(Closed, await page.HeapUsedAsync(), null)];
        }
        catch (Exception error)
        {
            return [new HeapResult(Open, 0, error.Message), new HeapResult(Closed, 0, error.Message)];
        }
    }
}
