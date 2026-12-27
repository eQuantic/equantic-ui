using BenchBoard.Harness.Frameworks;
using BenchBoard.Harness.Results;

namespace BenchBoard.Harness.Measurement;

/// <summary>What each model still does when the network goes away after the page loaded: a toggle is the gesture.</summary>
public sealed class OfflineScenario(BenchBrowser browser, PageScripts scripts, int proxyPort)
{
    public async Task<OfflineResult> RunAsync(Framework framework)
    {
        try
        {
            await using var context = await browser.NewContextAsync();
            await using var measured = await MeasuredPage.OpenAsync(context, NetworkProfile.Unthrottled, scripts.For(Route.Items));
            await measured.NavigateAsync(framework.Url(proxyPort, Route.Items.Path));
            await measured.WaitForFirstClickAsync(TimeSpan.FromSeconds(120));
            await context.SetOfflineAsync(true);
            try
            {
                await measured.RunGestureAsync("toggle", 0, TimeSpan.FromSeconds(3));
                return new OfflineResult(true, null);
            }
            catch (Microsoft.Playwright.PlaywrightException)
            {
                return new OfflineResult(false, null);
            }
        }
        catch (Exception error)
        {
            return new OfflineResult(false, error.Message);
        }
    }
}
