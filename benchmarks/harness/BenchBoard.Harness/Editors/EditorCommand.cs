using BenchBoard.Harness.Cli;
using BenchBoard.Harness.Editors.Reporting;
using BenchBoard.Harness.Results;

namespace BenchBoard.Harness.Editors;

/// <summary>The harness's commands over the code editors: <c>run</c>, <c>report</c> and <c>pending</c>, as for the frameworks.</summary>
public sealed class EditorCommand(RunOptions options)
{
    public async Task<int> RunAsync()
    {
        var catalog = new EditorCatalog();
        var publisher = new EditorReportPublisher(options.Repository, catalog);
        switch (options.Command)
        {
            case "run":
                return await new EditorRun(options, catalog, publisher).RunAsync();
            case "report":
                var folder = new RunFolder(options.Out);
                publisher.WriteRunReport(folder);
                if (options.Publish) publisher.Publish(folder);
                return 0;
            case "pending":
                publisher.WritePending();
                return 0;
            default:
                Console.Error.WriteLine($"Unknown command '{options.Command}'. Use run, report or pending.");
                return 64;
        }
    }
}
