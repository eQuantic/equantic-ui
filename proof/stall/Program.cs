using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Security;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using BenchBoard.Harness.Frameworks;
using BenchBoard.Harness.Hosting;
using BenchBoard.Harness.Measurement;
using BenchBoard.Harness.Parity;

// stall gesture <artifacts> <out> <minutes>: the parity check over the eQuantic.UI app, the apps, the proxy and the browser started again each time.
// stall calls <artifacts> <out> <n>: the form's own action, n times each way: from the browser and from HttpClient, through the proxy and straight to the app.
const int ProxyPort = 8443;
var (mode, artifacts, output) = (args[0], args[1], args[2]);
var catalog = new FrameworkCatalog().All;
var equantic = catalog[0];
var direct = $"http://127.0.0.1:{equantic.Port}";
var proxied = $"https://{equantic.Host}:{ProxyPort}";
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

async Task Hosted(string logs, Func<Task> body)
{
    var started = new List<IAsyncDisposable>();
    try
    {
        foreach (var framework in catalog)
            started.Add(await AppProcess.StartAsync(framework, Path.Combine(artifacts, framework.Id), framework.Port, Path.Combine(logs, framework.Id + ".log")));
        started.Add(await ProxyProcess.StartAsync(Path.Combine(artifacts, "proxy"), ProxyPort, catalog, Path.Combine(logs, "proxy.log")));
        await body();
    }
    finally
    {
        foreach (var one in Enumerable.Reverse(started)) await one.DisposeAsync();
    }
}

if (mode == "gesture")
{
    var until = DateTime.UtcNow.AddMinutes(double.Parse(args[3]));
    var answers = new List<(double Ms, int Run)>();
    var (runs, failed, warned) = (0, 0, 0);
    while (DateTime.UtcNow < until)
    {
        var run = ++runs;
        var logs = Path.Combine(output, $"run-{run:000}");
        await Hosted(logs, async () =>
        {
            await using var browser = await BenchBrowser.LaunchAsync();
            var (result, _) = await new ParityCheck(browser, new PageScripts(), ProxyPort, new ParityScript()).RunAsync([equantic]);
            if (result.Passed) return;
            failed++;
            foreach (var line in result.Failures.Concat(result.Differences)) Console.WriteLine($"run {run}: {line}");
            foreach (var request in result.Browser[equantic.Id].FailedRequests) Console.WriteLine($"run {run}: {request}");
        });
        var log = File.ReadAllText(Path.Combine(logs, equantic.Id + ".log"));
        var posts = Regex.Matches(log, @"Request finished \S+ POST \S+ - (\d+) .* ([\d.]+)ms").Select(match => double.Parse(match.Groups[2].Value)).ToArray();
        if (posts.Length != 1) Console.WriteLine($"run {run}: {posts.Length} posts in the app's log");
        answers.AddRange(posts.Select(ms => (ms, run)));
        var warning = log.Contains("ServerActionsEndpoint[0]");
        if (warning) { warned++; Console.WriteLine($"run {run}: the endpoint logged a warning"); }
        // Only a run worth reading keeps its logs.
        if (!warning && posts.All(ms => ms < 250)) Directory.Delete(logs, recursive: true);
    }

    Say("the form's action, as the app timed it", answers.Select(answer => answer.Ms).ToList(), 0);
    Console.WriteLine($"runs {runs}, failed {failed}, with a warning of the endpoint {warned}, past 250 ms {answers.Count(answer => answer.Ms > 250)}");
    foreach (var (ms, run) in answers.OrderByDescending(answer => answer.Ms).Take(5)) Console.WriteLine($"  run {run}: {ms:0.0} ms");
    return;
}

var n = int.Parse(args[3]);
await Hosted(Path.Combine(output, "calls"), async () =>
{
    await using var browser = await BenchBrowser.LaunchAsync();
    var body = await FormBody(browser);
    Console.WriteLine($"the action's body is {Encoding.UTF8.GetByteCount(body)} bytes");

    var times = new Dictionary<string, (List<double> Ms, int Failed)>();
    void Add(string kind, IEnumerable<double[]> read)
    {
        var (ms, bad) = times.GetValueOrDefault(kind, ([], 0));
        foreach (var one in read) { ms.Add(one[0]); if (one[1] != 200) bad++; }
        times[kind] = (ms, bad);
    }

    // Blocks of each kind in turn, so what the machine does meanwhile falls on all of them.
    const int Block = 100;
    foreach (var (name, origin) in new[] { ("proxied", proxied), ("direct", direct) }) await Browser(origin, 5);
    for (var done = 0; done < n; done += Block)
    {
        foreach (var (name, origin) in new[] { ("proxied", proxied), ("direct", direct) })
        {
            Add($"browser, one page, {name}", await Browser(origin, Block));
            Add($"HttpClient, one connection, {name}", await Client(origin, Block, reuse: true));
            Add($"HttpClient, a connection each, {name}", await Client(origin, Block / 4, reuse: false));
            for (var page = 0; page < 5; page++) Add($"browser, a page each, {name}", await Browser(origin, 1));
        }
    }

    foreach (var (kind, (ms, bad)) in times.OrderBy(pair => pair.Key)) Say(kind, ms, bad);

    async Task<double[][]> Browser(string origin, int count)
    {
        await using var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync(origin + "/form");
        var flat = await page.EvaluateAsync<double[]>("""
            async ([body, count]) => {
              const read = [];
              for (let i = 0; i < count; i++) {
                const from = performance.now();
                const answer = await fetch('/api/_equantic/actions', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body });
                await answer.text();
                read.push(performance.now() - from + 0.0001, answer.status);
              }
              return read;
            }
            """, new object[] { body, count });
        return [.. flat.Chunk(2)];
    }

    async Task<double[][]> Client(string origin, int count, bool reuse)
    {
        var read = new List<double[]>();
        HttpClient? client = null;
        for (var i = 0; i < count; i++)
        {
            if (client is null || !reuse)
            {
                client?.Dispose();
                client = new HttpClient(new SocketsHttpHandler
                {
                    SslOptions = new SslClientAuthenticationOptions { RemoteCertificateValidationCallback = (_, _, _, _) => true },
                    ConnectCallback = async (connect, cancellation) =>
                    {
                        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
                        await socket.ConnectAsync(IPAddress.Loopback, connect.DnsEndPoint.Port, cancellation);
                        return new NetworkStream(socket, ownsSocket: true);
                    },
                });
            }

            using var request = new HttpRequestMessage(HttpMethod.Post, origin + "/api/_equantic/actions")
            {
                Version = origin == proxied ? HttpVersion.Version20 : HttpVersion.Version11,
                VersionPolicy = HttpVersionPolicy.RequestVersionExact,
                Content = new StringContent(body, Encoding.UTF8, new MediaTypeHeaderValue("application/json")),
            };
            var from = Stopwatch.GetTimestamp();
            using var answer = await client.SendAsync(request);
            await answer.Content.ReadAsStringAsync();
            read.Add([Stopwatch.GetElapsedTime(from).TotalMilliseconds, (int)answer.StatusCode]);
        }

        client?.Dispose();
        return [.. read];
    }
});

// The body the page itself sends, taken from the form filled the way the parity check fills it.
async Task<string> FormBody(BenchBrowser browser)
{
    await using var context = await browser.NewContextAsync();
    var scripts = new PageScripts();
    await using var measured = await MeasuredPage.OpenAsync(context, NetworkProfile.Unthrottled, scripts, Route.Form, 600);
    var calls = measured.WatchCalls();
    string? body = null;
    measured.Page.Request += (_, request) => { if (request.Method == "POST") body = request.PostData; };
    await measured.NavigateAsync(equantic.Url(ProxyPort, "/form"));
    await measured.WaitForFirstClickAsync(TimeSpan.FromSeconds(60));
    var page = new BenchBoardPage(measured.Page, scripts, calls, TimeSpan.FromSeconds(20));
    foreach (var step in new ParityScript().Segments.Single(segment => segment.Name == "form").Steps)
    {
        await step.Gesture(page);
        await page.ReadSettledAsync();
    }

    return body ?? throw new InvalidOperationException("The form posted nothing.");
}

static void Say(string kind, List<double> ms, int bad)
{
    ms.Sort();
    double At(double share) => ms[(int)Math.Min(ms.Count - 1, Math.Floor(ms.Count * share))];
    Console.WriteLine($"| {kind} | {ms.Count} | {bad} | {At(0.5):0.0} | {At(0.99):0.0} | {ms[^1]:0.0} | {ms.Count(one => one > 250)} |");
}
