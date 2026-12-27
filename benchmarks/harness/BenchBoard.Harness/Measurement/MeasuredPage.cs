using BenchBoard.Harness.Frameworks;
using Microsoft.Playwright;

namespace BenchBoard.Harness.Measurement;

/// <summary>
/// A browser page with the three things every measurement needs installed before it navigates: the emulated
/// network and CPU, the recorder of what crosses the wire, and the scripts that run inside it.
/// </summary>
public sealed class MeasuredPage : IAsyncDisposable
{
    private readonly ICDPSession _session;

    private MeasuredPage(IPage page, ICDPSession session, WireRecorder wire)
    {
        Page = page;
        _session = session;
        Wire = wire;
    }

    public IPage Page { get; }

    /// <summary>What the page threw, uncaught, since it opened: an app that works but throws is not the same app.</summary>
    public List<string> PageErrors { get; } = [];

    public WireRecorder Wire { get; }

    /// <param name="installed">What runs in the page before any script of its own, in this order.</param>
    public static async Task<MeasuredPage> OpenAsync(IBrowserContext context, NetworkProfile profile, params IEnumerable<string> installed)
    {
        var page = await context.NewPageAsync();
        var session = await context.NewCDPSessionAsync(page);
        var wire = new WireRecorder();
        wire.Attach(session);
        await session.SendAsync("Network.enable");
        if (profile.LatencyMs > 0 || profile.DownKbps > 0 || profile.UpKbps > 0)
        {
            await session.SendAsync("Network.emulateNetworkConditions", new Dictionary<string, object>
            {
                ["offline"] = false,
                ["latency"] = profile.LatencyMs,
                ["downloadThroughput"] = profile.DownKbps > 0 ? profile.DownKbps * 1000 / 8 : -1,
                ["uploadThroughput"] = profile.UpKbps > 0 ? profile.UpKbps * 1000 / 8 : -1,
            });
        }

        if (profile.CpuSlowdown > 1)
        {
            await session.SendAsync("Emulation.setCPUThrottlingRate", new Dictionary<string, object> { ["rate"] = profile.CpuSlowdown });
        }

        foreach (var script in installed) await page.AddInitScriptAsync(script);
        var measured = new MeasuredPage(page, session, wire);
        page.PageError += (_, message) => measured.PageErrors.Add(message);
        return measured;
    }

    /// <summary>
    /// Starts following what the page asks its server for. It reads every message of a WebSocket, so only a check that
    /// measures nothing asks for it, before the page navigates.
    /// </summary>
    public PageCalls WatchCalls()
    {
        var calls = new PageCalls(TimeProvider.System);
        calls.Attach(_session);
        return calls;
    }

    /// <summary>Starts the navigation and returns when the response has begun: the load is then watched, not awaited.</summary>
    public Task NavigateAsync(string url) =>
        Page.GotoAsync(url, new PageGotoOptions { WaitUntil = WaitUntilState.Commit, Timeout = 120_000 });

    /// <summary>Waits for the probe's click to work and returns the paints and the click, in milliseconds from the navigation.</summary>
    public async Task<(double? Fcp, double? Lcp, double FirstClick)> WaitForFirstClickAsync(TimeSpan timeout)
    {
        await Page.WaitForFunctionAsync("() => window.__bb && window.__bb.firstClick !== null",
            null, new PageWaitForFunctionOptions { Timeout = (float)timeout.TotalMilliseconds, PollingInterval = 25 });
        var read = await Page.EvaluateAsync<double?[]>("() => [window.__bb.fcp, window.__bb.lcp, window.__bb.firstClick]");
        return (read[0], read[1], read[2]!.Value);
    }

    /// <summary>Runs a named gesture inside the page and returns its latency in milliseconds.</summary>
    public Task<double> RunGestureAsync(string name, int argument, TimeSpan timeout) =>
        Page.EvaluateAsync<double>("([name, argument, timeout]) => window.__bbRun(name, argument, timeout)",
            new object[] { name, argument, (int)timeout.TotalMilliseconds });

    /// <summary>The JS heap in use, in bytes, after a garbage collection.</summary>
    public async Task<long> HeapUsedAsync()
    {
        await _session.SendAsync("HeapProfiler.collectGarbage");
        var usage = await _session.SendAsync("Runtime.getHeapUsage");
        return (long)usage!.Value.GetProperty("usedSize").GetDouble();
    }

    /// <summary>How long the page's main thread has worked since the first call, in milliseconds.</summary>
    public async Task<double> MainThreadMsAsync()
    {
        await _session.SendAsync("Performance.enable");
        var read = await _session.SendAsync("Performance.getMetrics");
        return read!.Value.GetProperty("metrics").EnumerateArray()
            .Single(metric => metric.GetProperty("name").GetString() == "TaskDuration").GetProperty("value").GetDouble() * 1000;
    }

    /// <summary>Turns the wheel over a point of the page, through the browser's own input, and returns when it stopped.</summary>
    public Task WheelAsync(double x, double y, int distance, int pixelsPerSecond) =>
        _session.SendAsync("Input.synthesizeScrollGesture", new Dictionary<string, object>
        {
            ["x"] = x,
            ["y"] = y,
            ["yDistance"] = -distance,
            ["speed"] = pixelsPerSecond,
            ["gestureSourceType"] = "mouse",
        });

    public ValueTask DisposeAsync() => new(Page.CloseAsync());
}
