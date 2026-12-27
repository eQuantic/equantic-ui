using BenchBoard.Harness.Cli;
using BenchBoard.Harness.Frameworks;
using BenchBoard.Harness.Measurement;

namespace BenchBoard.Harness.Hosting;

/// <summary>What a run stands on while it lasts: its published apps, the one proxy in front of them and the one browser.</summary>
public sealed class BenchHost : IAsyncDisposable
{
    private readonly List<AppProcess> _apps = [];
    private ProxyProcess? _proxy;
    private BenchBrowser? _browser;

    private BenchHost()
    {
    }

    public BenchBrowser Browser => _browser!;

    /// <summary>Starts the apps, the proxy and the browser, and stops what had started when one of them does not.</summary>
    /// <param name="logs">Where each program's output goes, a file each.</param>
    /// <param name="caches">
    /// Whether the browser takes the proxy's certificate as good and so keeps what it loads. The frameworks' run says it does
    /// not (benchmarks/README.md), and its figures are read against the published one.
    /// </param>
    public static async Task<BenchHost> StartAsync(RunOptions options, IReadOnlyList<ServedApp> apps, string logs, bool caches = false)
    {
        var host = new BenchHost();
        try
        {
            foreach (var app in apps)
            {
                Console.WriteLine($"Starting {app.Id} on :{app.Port}");
                host._apps.Add(await AppProcess.StartAsync(app, Path.Combine(options.Artifacts, app.Artifact), app.Port, Path.Combine(logs, $"{app.Id}.log")));
            }

            host._proxy = await ProxyProcess.StartAsync(Path.Combine(options.Artifacts, "proxy"), options.ProxyPort, apps, Path.Combine(logs, "proxy.log"));
            using var certificate = caches ? await host._proxy.CertificateAsync() : null;
            host._browser = await BenchBrowser.LaunchAsync(certificate);
            return host;
        }
        catch
        {
            await host.DisposeAsync();
            throw;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_browser is not null) await _browser.DisposeAsync();
        if (_proxy is not null) await _proxy.DisposeAsync();
        foreach (var app in _apps) await app.DisposeAsync();
    }
}
