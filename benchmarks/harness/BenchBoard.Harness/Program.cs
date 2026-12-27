using BenchBoard.Harness.Cli;
using BenchBoard.Harness.Editors;
using BenchBoard.Harness.Frameworks;
using BenchBoard.Harness.Reporting;
using BenchBoard.Harness.Results;

// run:     serve the published apps behind the proxy, check parity, measure, write the run's folder and report.
// report:  write the report of a run's folder (--out <run folder>), and publish it with --publish.
// pending: write the report and the README section with every value as the placeholder.
//
// With --editors each is the code editors' (benchmarks/editors), and the frameworks' files are left as they are.
RunOptions options;
try
{
    options = RunOptions.Parse(args);
}
catch (ArgumentException error)
{
    Console.Error.WriteLine(error.Message);
    return 64;
}

if (options.Editors) return await new EditorCommand(options).RunAsync();

var catalog = new FrameworkCatalog();
switch (options.Command)
{
    case "run":
        return await new BenchmarkRun(options).RunAsync();
    case "report":
    {
        var folder = new RunFolder(options.Out);
        var publisher = new ReportPublisher(options.Repository, catalog);
        publisher.WriteRunReport(folder);
        if (options.Publish) publisher.Publish(folder);
        return 0;
    }
    case "pending":
        new ReportPublisher(options.Repository, catalog).WritePending();
        return 0;
    default:
        Console.Error.WriteLine($"Unknown command '{options.Command}'. Use run, report or pending.");
        return 64;
}
