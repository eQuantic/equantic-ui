using Microsoft.Playwright;

namespace BenchBoard.Harness.Measurement;

/// <summary>
/// The one Chromium every measurement of a run uses, launched once: the same browser version for the three
/// apps. Each measurement takes a context of its own, so a cold load never inherits another's cache.
/// </summary>
public sealed class BenchBrowser : IAsyncDisposable
{
    private readonly IPlaywright _playwright;

    private BenchBrowser(IPlaywright playwright, IBrowser browser)
    {
        _playwright = playwright;
        Browser = browser;
    }

    public IBrowser Browser { get; }

    public string Version => Browser.Version;

    /// <param name="proxyKeyHash">
    /// The hash of the proxy's certificate key. The browser is told to expect that one key instead of ignoring
    /// certificate errors: a browser that ignores them does not cache, and a warm load would be cold.
    /// </param>
    public static async Task<BenchBrowser> LaunchAsync(string proxyKeyHash)
    {
        var playwright = await Playwright.CreateAsync();
        var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true,
            Args = [$"--ignore-certificate-errors-spki-list={proxyKeyHash}"],
        });
        return new BenchBrowser(playwright, browser);
    }

    /// <summary>A browser profile with nothing cached.</summary>
    public Task<IBrowserContext> NewContextAsync() =>
        Browser.NewContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = 1280, Height = 720 },
            ServiceWorkers = ServiceWorkerPolicy.Block,
        });

    public async ValueTask DisposeAsync()
    {
        await Browser.CloseAsync();
        _playwright.Dispose();
    }
}
