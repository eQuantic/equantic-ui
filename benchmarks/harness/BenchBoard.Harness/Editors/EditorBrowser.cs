using BenchBoard.Harness.Frameworks;
using BenchBoard.Harness.Measurement;
using Microsoft.Playwright;

namespace BenchBoard.Harness.Editors;

/// <summary>Opens an editor's page with a file, each time in a browser that has nothing cached unless it is handed one.</summary>
/// <param name="setup">The labelled setup the pages are opened in, or null for the one that has on what the three have.</param>
public sealed class EditorBrowser(BenchBrowser browser, int proxyPort, string? setup = null, EditorLimits? limits = null)
{
    private readonly EditorLimits _limits = limits ?? new EditorLimits();

    public Task<IBrowserContext> NewContextAsync() => browser.NewContextAsync();

    public Task<DrivenEditor> OpenAsync(IBrowserContext context, NetworkProfile profile, ServedApp editor, EditorFile file) =>
        DrivenEditor.OpenAsync(context, profile, editor.Url(proxyPort, $"/?doc={file.Name}{(setup is null ? "" : $"&setup={setup}")}"), file, _limits);

    /// <summary>Opens a file on this machine's own network and hands it over as it came, with nothing typed in it.</summary>
    public async Task<T> WithAsync<T>(ServedApp editor, EditorFile file, Func<DrivenEditor, Task<T>> use)
    {
        await using var context = await NewContextAsync();
        await using var page = await OpenAsync(context, NetworkProfile.Unthrottled, editor, file);
        await page.ClearAsync();
        return await use(page);
    }
}
