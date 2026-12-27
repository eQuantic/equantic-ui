using BenchBoard.Harness.Editors.Results;
using BenchBoard.Harness.Frameworks;
using Microsoft.Playwright;

namespace BenchBoard.Harness.Editors.Scenarios;

/// <summary>Opens a file, typing from the first moment until a key writes.</summary>
/// <param name="caches"><c>cold</c>, with nothing cached, and after it <c>warm</c>, the same page again in the same browser.</param>
public sealed class OpeningScenario(EditorBrowser browser, NetworkProfile profile, params string[] caches)
{
    public async Task<IReadOnlyList<OpeningResult>> RunAsync(ServedApp editor, EditorFile file)
    {
        await using var context = await browser.NewContextAsync();
        var openings = new List<OpeningResult>();
        foreach (var cache in caches) openings.Add(await OpenAsync(context, editor, file, cache));
        return openings;
    }

    private async Task<OpeningResult> OpenAsync(IBrowserContext context, ServedApp editor, EditorFile file, string cache)
    {
        try
        {
            await using var page = await browser.OpenAsync(context, profile, editor, file);
            return new OpeningResult(file.Name, profile.Name, cache, page.Requests.Sum(request => request.Bytes), page.FirstLineMs, page.FirstKeyMs, page.Requests, null);
        }
        catch (Exception error)
        {
            return new OpeningResult(file.Name, profile.Name, cache, 0, null, null, [], error.Message);
        }
    }
}
