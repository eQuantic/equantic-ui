using System.Text.Json;
using BenchBoard.Harness.Frameworks;
using BenchBoard.Harness.Hosting;
using BenchBoard.Harness.Measurement;
using BenchBoard.Harness.Parity;
using BenchBoard.Harness.Reporting;
using BenchBoard.Harness.Results;

namespace BenchBoard.Harness.Cli;

/// <summary>
/// A whole run: it serves the three published apps behind the one proxy, checks that the apps behave alike and that
/// the proxy speaks HTTP/2, then runs the rounds with the frameworks in a different shuffled order each
/// time, writing every round's raw JSON as it ends, and writes the run's report. A run that fails parity
/// measures nothing.
/// </summary>
public sealed class BenchmarkRun(RunOptions options)
{
    private readonly FrameworkCatalog _catalog = new();
    private readonly Json _json = new();

    public async Task<int> RunAsync()
    {
        var frameworks = options.Frameworks is null
            ? _catalog.All
            : options.Frameworks.Split(',').Select(_catalog.Get).ToArray();
        var plan = RunPlan.For(options);
        var started = DateTimeOffset.UtcNow;
        var runId = $"{started:yyyyMMdd-HHmmss}-{options.Commit[..Math.Min(8, options.Commit.Length)]}";
        var folder = new RunFolder(Path.Combine(options.Out, runId));
        var order = new RoundOrder(options.Seed);
        var orders = new Dictionary<string, IReadOnlyList<string>>();
        var metadata = new RunMetadata(runId, started, null, options.Commit, options.ReleaseTag, options.Quick, plan.Rounds,
            plan.DetailRounds, options.Seed, frameworks.Select(framework => framework.Id).ToArray(), orders);
        folder.WriteRun(metadata);
        Console.WriteLine($"Run {runId}: {plan.Rounds} rounds, {(options.Quick ? "quick" : "main")}, writing {folder.Path}");

        var apps = new List<AppProcess>();
        ProxyProcess? proxy = null;
        BenchBrowser? browser = null;
        try
        {
            foreach (var framework in frameworks)
            {
                Console.WriteLine($"Starting {framework.Id} on :{framework.Port}");
                apps.Add(await AppProcess.StartAsync(framework, Path.Combine(options.Artifacts, framework.Id), framework.Port,
                    Path.Combine(folder.Logs, $"{framework.Id}.log")));
            }

            proxy = await ProxyProcess.StartAsync(Path.Combine(options.Artifacts, "proxy"), options.ProxyPort, frameworks,
                Path.Combine(folder.Logs, "proxy.log"));
            browser = await BenchBrowser.LaunchAsync();
            var scripts = new PageScripts();

            var environment = new EnvironmentCollector(options.Repository, options.Artifacts).Collect(browser.Version);
            _json.Write(folder.EnvironmentFile, environment);
            File.WriteAllText(folder.EnvironmentMarkdown, new EnvironmentMarkdown().Render(environment, metadata));
            _json.Write(folder.FactsFile, frameworks.Select(new AppFactsCollector(options.Repository, options.Artifacts, options.BuildSeconds).Collect).ToArray());

            // First, because it says what keeps a page from starting: the check of the protocol only waits for it.
            Console.WriteLine("Checking that the three apps behave alike");
            var parity = await new ParityCheck(browser, scripts, options.ProxyPort, new ParityScript()).RunAsync(frameworks);
            _json.Write(folder.ParityFile, parity.Result);
            if (!parity.Result.Passed)
            {
                foreach (var failure in parity.Result.Failures) Console.Error.WriteLine("FAILED: " + failure);
                foreach (var difference in parity.Result.Differences) Console.Error.WriteLine("PARITY: " + difference);
                foreach (var refusal in parity.Result.Refusals) Console.Error.WriteLine("REFUSED: " + refusal);
                foreach (var (id, log) in parity.Result.Browser)
                    foreach (var request in log.FailedRequests)
                        Console.Error.WriteLine($"REQUEST: {id} at '{request.Step}': {request.Request} {request.Status?.ToString() ?? request.Error}");
                Console.Error.WriteLine(parity.Result switch
                {
                    { Differences.Count: > 0 } => "The apps do not behave alike. That is a benchmark bug and nothing was measured.",
                    { Failures.Count: > 0 } => "A step of the check could not be read, so nothing was measured.",
                    _ => "A request of an app's page was refused. That is a benchmark bug and nothing was measured.",
                });
                Console.Error.WriteLine($"What each browser said is in {folder.ParityFile}");
                return 2;
            }

            Console.WriteLine($"Parity holds over {parity.Result.Frameworks.First().Value.Count} steps");
            Console.WriteLine("Checking that the proxy serves every app over HTTP/2");
            await new ProtocolCheck(browser, scripts, options.ProxyPort).EnsureHttp2Async(frameworks);

            var screenshots = new ScreenshotScenario(browser, scripts, options.ProxyPort);
            foreach (var framework in frameworks) await screenshots.RunAsync(framework, folder.Screenshots);

            var runner = new RoundRunner(browser, scripts, plan, options.ProxyPort, options.Artifacts, folder.Logs);
            for (var round = 1; round <= plan.Rounds; round++)
            {
                var shuffled = order.For(round, frameworks);
                orders[$"{round}"] = shuffled.Select(framework => framework.Id).ToArray();
                folder.WriteRun(metadata with { Orders = new Dictionary<string, IReadOnlyList<string>>(orders) });
                for (var position = 0; position < shuffled.Count; position++)
                {
                    Console.WriteLine($"Round {round}/{plan.Rounds}: {shuffled[position].Id} ({position + 1} of {shuffled.Count})");
                    var result = await runner.RunAsync(round, position + 1, shuffled[position]);
                    folder.WriteRound(result);
                    if (result.Error is not null) Console.Error.WriteLine($"  round failed, kept as data: {result.Error}");
                }
            }

            folder.WriteRun(metadata with { FinishedAt = DateTimeOffset.UtcNow, Orders = new Dictionary<string, IReadOnlyList<string>>(orders) });
            var publisher = new ReportPublisher(options.Repository, _catalog);
            publisher.WriteRunReport(folder);
            if (options.Publish) publisher.Publish(folder);
            Console.WriteLine($"Report: {(options.Publish ? Path.Combine(options.Repository, "benchmarks", "REPORT.md") : folder.ReportFile)}");
            return 0;
        }
        finally
        {
            if (browser is not null) await browser.DisposeAsync();
            if (proxy is not null) await proxy.DisposeAsync();
            foreach (var app in apps) await app.DisposeAsync();
        }
    }
}
