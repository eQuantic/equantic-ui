using BenchBoard.Harness.Editors.Results;
using BenchBoard.Harness.Frameworks;

namespace BenchBoard.Harness.Editors.Scenarios;

/// <summary>Types the same text over and over on the middle line of a document.</summary>
public sealed class TypingScenario(EditorBrowser browser, int texts)
{
    public async Task<TypingResult> RunAsync(ServedApp editor, EditorFile file)
    {
        var shown = new List<double>();
        var worked = new List<double>();
        try
        {
            return await browser.WithAsync(editor, file, async page =>
            {
                await page.ToTheMiddleAsync();
                for (var i = 0; i < texts; i++)
                {
                    var keys = await page.TypeAsync(EditorFile.Typed);
                    shown.AddRange(keys.ShownMs);
                    worked.Add(keys.MainThreadMsPerKey);
                }

                return new TypingResult(file.Name, shown, worked, null);
            });
        }
        catch (Exception error)
        {
            // No figure is taken from a text that was not shown whole.
            return new TypingResult(file.Name, [], [], error.Message);
        }
    }
}
