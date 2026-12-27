using BenchBoard.Harness.Frameworks;
using BenchBoard.Harness.Results;

namespace BenchBoard.Harness.Measurement;

/// <summary>
/// The browser's JS heap, after a garbage collection, once each route is loaded and after navigating the three
/// routes over and over. A WebAssembly app's own memory is an ArrayBuffer the JS heap does not count, so for
/// that app the figure is the part the JavaScript side holds: the report says so beside the number.
/// </summary>
public sealed class HeapScenario(BenchBrowser browser, PageScripts scripts, int proxyPort, int cycles)
{
    private static readonly TimeSpan GestureTimeout = TimeSpan.FromSeconds(30);

    public async Task<IReadOnlyList<HeapResult>> RunAsync(Framework framework)
    {
        var results = new List<HeapResult>();
        foreach (var route in Route.All)
        {
            results.Add(await OneAsync($"after loading {route.Path}", async () =>
            {
                await using var context = await browser.NewContextAsync();
                await using var measured = await MeasuredPage.OpenAsync(context, NetworkProfile.Unthrottled, scripts.For(route));
                await measured.NavigateAsync(framework.Url(proxyPort, route.Path));
                await measured.WaitForFirstClickAsync(TimeSpan.FromSeconds(120));
                return await measured.HeapUsedAsync();
            }));
        }

        results.Add(await OneAsync($"after {cycles} rounds of navigating the three routes", async () =>
        {
            await using var context = await browser.NewContextAsync();
            await using var measured = await MeasuredPage.OpenAsync(context, NetworkProfile.Unthrottled, scripts.For(Route.Items));
            await measured.NavigateAsync(framework.Url(proxyPort, Route.Items.Path));
            await measured.WaitForFirstClickAsync(TimeSpan.FromSeconds(120));
            for (var i = 0; i < cycles; i++)
            {
                await measured.RunGestureAsync("routeGrid", i, GestureTimeout);
                await measured.RunGestureAsync("routeForm", i, GestureTimeout);
                await measured.RunGestureAsync("routeHome", i, GestureTimeout);
            }

            return await measured.HeapUsedAsync();
        }));
        return results;
    }

    private static async Task<HeapResult> OneAsync(string label, Func<Task<long>> measure)
    {
        try
        {
            return new HeapResult(label, await measure(), null);
        }
        catch (Exception error)
        {
            return new HeapResult(label, 0, error.Message);
        }
    }
}
