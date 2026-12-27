using BenchBoard.Harness.Frameworks;

namespace BenchBoard.Harness.Measurement;

/// <summary>A picture of every route as every app drew it, so a report shows the three share one visual target.</summary>
public sealed class ScreenshotScenario(BenchBrowser browser, PageScripts scripts, int proxyPort)
{
    public async Task RunAsync(Framework framework, string folder)
    {
        Directory.CreateDirectory(folder);
        foreach (var route in Route.All)
        {
            await using var context = await browser.NewContextAsync();
            await using var measured = await MeasuredPage.OpenAsync(context, NetworkProfile.Unthrottled, scripts.For(route));
            await measured.NavigateAsync(framework.Url(proxyPort, route.Path));
            await measured.WaitForFirstClickAsync(TimeSpan.FromSeconds(120));
            await Task.Delay(500);
            await measured.Page.ScreenshotAsync(new Microsoft.Playwright.PageScreenshotOptions
            {
                Path = Path.Combine(folder, $"{framework.Id}-{route.Name}.png"),
            });
        }
    }
}
