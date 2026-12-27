using BenchBoard.Harness.Editors.Results;
using BenchBoard.Harness.Reporting;
using BenchBoard.Harness.Results;

namespace BenchBoard.Harness.Editors.Reporting;

/// <summary>
/// Writes a run's report, as Markdown and as JSON: always into the run's own folder, and, when the run is to be published,
/// into <c>benchmarks/editors/REPORT.md</c> and <c>REPORT.json</c>. It commits nothing.
/// </summary>
public sealed class EditorReportPublisher(string repositoryRoot, EditorCatalog catalog)
{
    private readonly EditorReportBuilder _builder = new(catalog);
    private readonly EditorReportMarkdown _markdown = new();

    private string Editors => Path.Combine(repositoryRoot, "benchmarks", "editors");

    private IReadOnlyList<RunIndexEntry> History => new RunHistory(Path.Combine(Editors, "results")).Read();

    public void WriteRunReport(RunFolder folder) => Write(folder.ReportFile, folder.ReportJsonFile, Report(folder), []);

    /// <summary>Writes a run as the published report.</summary>
    public void Publish(RunFolder folder) => Write(Published("REPORT.md"), Published("REPORT.json"), Report(folder), History);

    /// <summary>Writes the pending report: what is committed before any run is published.</summary>
    public void WritePending() => Write(Published("REPORT.md"), Published("REPORT.json"), _builder.Build(null, null), []);

    private string Published(string file) => Path.Combine(Editors, file);

    private EditorReport Report(RunFolder folder) =>
        _builder.Build(EditorRunData.Load(folder), Path.GetRelativePath(Editors, folder.Path).Replace('\\', '/'));

    private void Write(string markdown, string json, EditorReport report, IReadOnlyList<RunIndexEntry> history)
    {
        File.WriteAllText(markdown, _markdown.Render(report, history));
        File.WriteAllText(json, PublishedJson.Render(report));
    }
}
