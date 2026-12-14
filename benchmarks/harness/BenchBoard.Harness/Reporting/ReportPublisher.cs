using BenchBoard.Harness.Frameworks;
using BenchBoard.Harness.Results;

namespace BenchBoard.Harness.Reporting;

/// <summary>
/// Writes a run's report, as Markdown and as JSON: always into the run's own folder, and, when the run is to be
/// published, into <c>benchmarks/REPORT.md</c>, <c>benchmarks/REPORT.json</c> and the root README's benchmark section
/// as well. It commits nothing: the files are in the working tree for a person to read and commit.
/// </summary>
public sealed class ReportPublisher(string repositoryRoot, FrameworkCatalog catalog)
{
    private readonly ReportWriter _writer = new(catalog);

    private readonly ReportJsonWriter _json = new(catalog);

    private string Benchmarks => Path.Combine(repositoryRoot, "benchmarks");

    private string ResultsFolder => Path.Combine(repositoryRoot, "benchmarks", "results");

    /// <summary>The runs under <c>benchmarks/results</c>, which the report's history lists.</summary>
    public IReadOnlyList<RunIndexEntry> History()
    {
        if (!Directory.Exists(ResultsFolder)) return [];
        var json = new Json();
        return Directory.GetDirectories(ResultsFolder)
            .Where(folder => File.Exists(new RunFolder(folder).RunFile))
            .Select(folder => (Folder: folder, Run: json.Read<RunMetadata>(new RunFolder(folder).RunFile)))
            .Where(entry => !entry.Run.Quick)
            .Select(entry => new RunIndexEntry(entry.Run.RunId, entry.Run.StartedAt, entry.Run.Commit, entry.Run.ReleaseTag,
                $"results/{Path.GetFileName(entry.Folder)}"))
            .ToArray();
    }

    public void WriteRunReport(RunFolder folder)
    {
        var summary = new RunSummary(folder.Load());
        File.WriteAllText(folder.ReportFile, _writer.Render(summary, []));
        File.WriteAllText(folder.ReportJsonFile, _json.Render(summary, RawData(folder)));
    }

    /// <summary>Writes the latest run as the published report and fills the root README's section.</summary>
    public void Publish(RunFolder folder)
    {
        var summary = new RunSummary(folder.Load());
        File.WriteAllText(Path.Combine(Benchmarks, "REPORT.md"), _writer.Render(summary, History()));
        File.WriteAllText(Path.Combine(Benchmarks, "REPORT.json"), _json.Render(summary, RawData(folder)));
        FillReadme(summary);
    }

    /// <summary>Writes the pending report and README section: what is committed before any run is published.</summary>
    public void WritePending()
    {
        File.WriteAllText(Path.Combine(Benchmarks, "REPORT.md"), _writer.Render(RunSummary.Empty, []));
        File.WriteAllText(Path.Combine(Benchmarks, "REPORT.json"), _json.Render(RunSummary.Empty, null));
        FillReadme(RunSummary.Empty);
    }

    /// <summary>Where a run's raw data is, relative to <c>benchmarks/</c>, as the report's history names it: <c>results/&lt;run&gt;</c>.</summary>
    public string RawData(RunFolder folder) => Path.GetRelativePath(Benchmarks, folder.Path).Replace('\\', '/');

    private void FillReadme(RunSummary summary)
    {
        var path = Path.Combine(repositoryRoot, "README.md");
        var section = new ReadmeSummary(catalog).Section(summary);
        File.WriteAllText(path, new ReadmeSection().Apply(File.ReadAllText(path), section));
    }
}
