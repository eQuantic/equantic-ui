using BenchBoard.Harness.Frameworks;
using BenchBoard.Harness.Hosting;
using BenchBoard.Harness.Results;

namespace BenchBoard.Harness.Measurement;

/// <summary>
/// What a connected session costs the server, for all three models and not only for the one that keeps its
/// components there. For each count, a fresh app process is started, its memory read at rest, that many
/// browser pages are opened on it and each does its first working click, and its memory is read again. The app
/// is reached directly, not through the proxy: what is measured is the process.
/// </summary>
public sealed class SessionScenario(BenchBrowser browser, PageScripts scripts, string artifacts, string logs, IReadOnlyList<int> counts)
{
    private const int PortOffset = 100;

    public async Task<IReadOnlyList<SessionResult>> RunAsync(Framework framework)
    {
        var results = new List<SessionResult>();
        foreach (var count in counts)
        {
            results.Add(await OneAsync(framework, count));
        }

        return results;
    }

    private async Task<SessionResult> OneAsync(Framework framework, int count)
    {
        try
        {
            await using var app = await AppProcess.StartAsync(framework, Path.Combine(artifacts, framework.Id),
                framework.Port + PortOffset, Path.Combine(logs, $"{framework.Id}-sessions-{count}.log"));
            await Task.Delay(2000);
            var baseline = await app.ResidentBytesAsync();

            await using var context = await browser.NewContextAsync();
            var pages = new List<MeasuredPage>();
            try
            {
                for (var i = 0; i < count; i++)
                {
                    var measured = await MeasuredPage.OpenAsync(context, NetworkProfile.Unthrottled, scripts.For(Route.Items));
                    pages.Add(measured);
                    await measured.NavigateAsync(app.Address + Route.Items.Path);
                }

                foreach (var measured in pages) await measured.WaitForFirstClickAsync(TimeSpan.FromSeconds(120));
                await Task.Delay(3000);
                return new SessionResult(count, baseline, await app.ResidentBytesAsync(), null);
            }
            finally
            {
                foreach (var measured in pages) await measured.DisposeAsync();
            }
        }
        catch (Exception error)
        {
            return new SessionResult(count, 0, 0, error.Message);
        }
    }
}
