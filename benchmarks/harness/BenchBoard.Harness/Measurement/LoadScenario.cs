using BenchBoard.Harness.Frameworks;
using BenchBoard.Harness.Results;

namespace BenchBoard.Harness.Measurement;

/// <summary>
/// Loads a route in a browser with nothing cached, and then again in the same browser: the bytes the page
/// cost until its first working click, FCP, LCP and the click's own time, under one network profile.
/// </summary>
public sealed class LoadScenario(BenchBrowser browser, PageScripts scripts, int proxyPort, NetworkProfile profile)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(180);

    public async Task<IReadOnlyList<LoadResult>> RunAsync(Framework framework, Route route)
    {
        try
        {
            await using var context = await browser.NewContextAsync();
            var cold = await LoadAsync(context, framework, route, "cold");
            var warm = await LoadAsync(context, framework, route, "warm");
            return [cold, warm];
        }
        catch (Exception error)
        {
            // A browser that cannot give a context fails this route's two loads, not the round's other routes.
            return [Failed(route, "cold", error), Failed(route, "warm", error)];
        }
    }

    private async Task<LoadResult> LoadAsync(Microsoft.Playwright.IBrowserContext context, Framework framework, Route route, string cache)
    {
        try
        {
            await using var measured = await MeasuredPage.OpenAsync(context, profile, scripts.For(route));
            await measured.NavigateAsync(framework.Url(proxyPort, route.Path));
            var (fcp, lcp, click) = await measured.WaitForFirstClickAsync(Timeout);
            var (requests, webSocketBytes) = measured.Wire.Snapshot();
            return new LoadResult(route.Path, cache, profile.Name, requests.Sum(request => request.Bytes) + webSocketBytes,
                webSocketBytes, fcp, lcp, click, requests, null);
        }
        catch (Exception error)
        {
            return Failed(route, cache, error);
        }
    }

    private LoadResult Failed(Route route, string cache, Exception error) =>
        new(route.Path, cache, profile.Name, 0, 0, null, null, null, [], error.Message);
}
