using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Playwright;

namespace BenchBoard.Harness.Measurement;

/// <summary>
/// The one Chromium every measurement of a run uses, launched once: the same browser version for the three
/// apps. Each measurement takes a context of its own, so a cold load never inherits another's cache.
/// </summary>
public sealed class BenchBrowser : IAsyncDisposable
{
    private readonly IPlaywright _playwright;
    private readonly bool _ignoresCertificates;

    private BenchBrowser(IPlaywright playwright, IBrowser browser, bool ignoresCertificates)
    {
        _playwright = playwright;
        Browser = browser;
        _ignoresCertificates = ignoresCertificates;
    }

    public IBrowser Browser { get; }

    public string Version => Browser.Version;

    /// <param name="trusted">
    /// The one certificate the browser takes as good, by its key. Without it the browser is told to ignore what is wrong with
    /// any, and Chromium keeps nothing it loaded over a certificate it ignored, so a second load then finds an empty cache.
    /// </param>
    public static async Task<BenchBrowser> LaunchAsync(X509Certificate2? trusted = null)
    {
        var playwright = await Playwright.CreateAsync();
        var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true,
            Args = trusted is null ? [] : [$"--ignore-certificate-errors-spki-list={Convert.ToBase64String(SHA256.HashData(trusted.PublicKey.ExportSubjectPublicKeyInfo()))}"],
        });
        return new BenchBrowser(playwright, browser, trusted is null);
    }

    /// <summary>A browser profile with nothing cached.</summary>
    public Task<IBrowserContext> NewContextAsync() =>
        Browser.NewContextAsync(new BrowserNewContextOptions
        {
            IgnoreHTTPSErrors = _ignoresCertificates,
            ViewportSize = new ViewportSize { Width = 1280, Height = 720 },
            ServiceWorkers = ServiceWorkerPolicy.Block,
        });

    public async ValueTask DisposeAsync()
    {
        await Browser.CloseAsync();
        _playwright.Dispose();
    }
}
