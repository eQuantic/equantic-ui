using BenchBoard.Harness.Frameworks;

namespace BenchBoard.Harness.Measurement;

/// <summary>
/// The proxy is only the fair one if the browser really reaches the apps over HTTP/2. Before a run measures,
/// every app's list is loaded once and every response must have come over <c>h2</c>.
/// </summary>
public sealed class ProtocolCheck(BenchBrowser browser, PageScripts scripts, int proxyPort)
{
    public async Task EnsureHttp2Async(IReadOnlyList<Framework> frameworks)
    {
        foreach (var framework in frameworks)
        {
            await using var context = await browser.NewContextAsync();
            await using var measured = await MeasuredPage.OpenAsync(context, NetworkProfile.Unthrottled, scripts.For(Route.Items));
            await measured.NavigateAsync(framework.Url(proxyPort, Route.Items.Path));
            await measured.WaitForFirstClickAsync(TimeSpan.FromSeconds(120));
            var (requests, _) = measured.Wire.Snapshot();
            var other = requests.FirstOrDefault(request => request.Protocol != "h2");
            if (requests.Count == 0 || other is not null)
            {
                throw new InvalidOperationException(
                    $"{framework.Id}: {(other is null ? "no response was seen" : $"{other.Url} came over '{other.Protocol}'")}, and the proxy must serve every app over HTTP/2.");
            }
        }
    }
}
