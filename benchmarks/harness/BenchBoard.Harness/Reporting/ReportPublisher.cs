using BenchBoard.Harness.Frameworks;
using BenchBoard.Harness.Results;

namespace BenchBoard.Harness.Reporting;

/// <summary>
/// Writes a run's report: always into the run's own folder, and, when the run is to be published, into
/// <c>benchmarks/REPORT.md</c> and the root README's benchmark section as well. It commits nothing: the files
/// are in the working tree for a person to read and commit.
/// </summary>
public sealed class ReportPublisher(string repositoryRoot, FrameworkCatalog catalog)
{
    private readonly ReportWriter _writer = new(catalog);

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
    }

    /// <summary>Writes the latest run as the published report and fills the root README's section.</summary>
    public void Publish(RunFolder folder)
    {
        var summary = new RunSummary(folder.Load());
        File.WriteAllText(Path.Combine(repositoryRoot, "benchmarks", "REPORT.md"), _writer.Render(summary, History()));
        FillReadme(summary);
    }

    /// <summary>Writes the pending report and README section: what is committed before any run is published.</summary>
    public void WritePending()
    {
        File.WriteAllText(Path.Combine(repositoryRoot, "benchmarks", "REPORT.md"), _writer.Render(RunSummary.Empty, []));
        FillReadme(RunSummary.Empty);
    }

    private void FillReadme(RunSummary summary)
    {
        var path = Path.Combine(repositoryRoot, "README.md");
        var section = new ReadmeSummary(catalog).Section(summary);
        File.WriteAllText(path, new ReadmeSection().Apply(File.ReadAllText(path), section));
    }
}
