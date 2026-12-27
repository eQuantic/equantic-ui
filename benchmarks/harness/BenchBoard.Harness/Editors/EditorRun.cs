using BenchBoard.Data;
using BenchBoard.Harness.Cli;
using BenchBoard.Harness.Editors.Reporting;
using BenchBoard.Harness.Editors.Results;
using BenchBoard.Harness.Hosting;
using BenchBoard.Harness.Results;

namespace BenchBoard.Harness.Editors;

/// <summary>
/// A whole run of the code editors: it serves the three published pages behind the one proxy, checks that every gesture
/// leaves the same text in the three, then runs the rounds in a different shuffled order each time, writing what each gave
/// as it ends, and writes the run's report. A run whose check finds a difference measures nothing.
/// </summary>
public sealed class EditorRun(RunOptions options, EditorCatalog catalog, EditorReportPublisher publisher)
{
    private readonly Json _json = new();

    public async Task<int> RunAsync()
    {
        var editors = options.Frameworks is null ? catalog.All : options.Frameworks.Split(',').Select(catalog.Get).ToArray();
        var plan = EditorPlan.For(options);
        var metadata = RunMetadata.Start(options, plan.Rounds, plan.Rounds, editors.Select(editor => editor.Id).ToArray());
        var folder = new RunFolder(Path.Combine(options.Out, metadata.RunId));
        folder.WriteRun(metadata);
        Console.WriteLine($"Run {metadata.RunId} of the code editors: {plan.Rounds} rounds, {(options.Quick ? "quick" : options.Setup ?? "main")}, writing {folder.Path}");

        await using var host = await BenchHost.StartAsync(options, editors, folder.Logs, caches: true);
        var environment = new EnvironmentCollector(options.Repository, options.Artifacts).Collect(host.Browser.Version);
        _json.Write(folder.EnvironmentFile, environment);
        File.WriteAllText(folder.EnvironmentMarkdown, new EnvironmentMarkdown().Render(environment, metadata));
        var versions = new EditorVersions(options.Repository, environment.EquanticUi);
        _json.Write(folder.FactsFile, new EditorRunFacts(options.Setup, editors.Select(editor => versions.Of(editor.Id)).ToArray()));

        var browser = new EditorBrowser(host.Browser, options.ProxyPort, options.Setup);
        var files = EditorDocuments.Names.Select(name => new EditorFile(name)).ToArray();
        Console.WriteLine("Checking that every gesture leaves the same text in the three");
        var parity = await new EditorParity(browser, files).RunAsync(editors);
        _json.Write(folder.ParityFile, parity);
        if (!parity.Passed)
        {
            foreach (var difference in parity.Differences) Console.Error.WriteLine("PARITY: " + difference);
            Console.Error.WriteLine($"The three do not hold the same text. That is a benchmark bug and nothing was measured. What each said is in {folder.ParityFile}");
            return 2;
        }

        Console.WriteLine($"Parity holds over {parity.States.First().Value.Count} states");
        Directory.CreateDirectory(folder.Screenshots);
        foreach (var editor in editors)
        {
            await browser.WithAsync(editor, files[0], async page =>
            {
                await page.ScreenshotAsync(Path.Combine(folder.Screenshots, $"{editor.Id}.png"));
                return true;
            });
        }

        var runner = new EditorRoundRunner(browser, plan, files.ToDictionary(file => file.Name));
        await new RoundLoop(folder, metadata).RunAsync(editors, runner.RunAsync);

        publisher.WriteRunReport(folder);
        if (options.Publish) publisher.Publish(folder);
        Console.WriteLine($"Report: {(options.Publish ? Path.Combine(options.Repository, "benchmarks", "editors", "REPORT.md") : folder.ReportFile)}");
        return 0;
    }
}
