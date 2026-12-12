namespace BenchBoard.Harness.Results;

/// <summary>The folder one run writes: raw JSON for every round and every check, the environment, and the screenshots.</summary>
public sealed class RunFolder(string path)
{
    private readonly Json _json = new();

    public string Path { get; } = path;

    public string RunFile => System.IO.Path.Combine(Path, "run.json");

    public string ParityFile => System.IO.Path.Combine(Path, "parity.json");

    public string EnvironmentFile => System.IO.Path.Combine(Path, "environment.json");

    public string EnvironmentMarkdown => System.IO.Path.Combine(Path, "ENVIRONMENT.md");

    public string FactsFile => System.IO.Path.Combine(Path, "facts.json");

    public string ReportFile => System.IO.Path.Combine(Path, "REPORT.md");

    /// <summary>The run's report for a program to read: the figures of <see cref="ReportFile"/> with their units.</summary>
    public string ReportJsonFile => System.IO.Path.Combine(Path, "REPORT.json");

    public string Screenshots => System.IO.Path.Combine(Path, "screenshots");

    public string Logs => System.IO.Path.Combine(Path, "logs");

    private string Rounds => System.IO.Path.Combine(Path, "rounds");

    public string RoundFile(int round, string framework) =>
        System.IO.Path.Combine(Rounds, $"round-{round:00}-{framework}.json");

    public void WriteRound(RoundResult result) => _json.Write(RoundFile(result.Round, result.Framework), result);

    public void WriteRun(RunMetadata metadata) => _json.Write(RunFile, metadata);

    /// <summary>Everything the folder holds, read back: what the report writer works from.</summary>
    public RunData Load()
    {
        var rounds = Directory.Exists(Rounds)
            ? Directory.GetFiles(Rounds, "round-*.json").Order().Select(file => _json.Read<RoundResult>(file)).ToArray()
            : [];
        return new RunData(
            _json.Read<RunMetadata>(RunFile),
            File.Exists(ParityFile) ? _json.Read<ParityResult>(ParityFile) : null,
            File.Exists(EnvironmentFile) ? _json.Read<EnvironmentInfo>(EnvironmentFile) : null,
            File.Exists(FactsFile) ? _json.Read<AppFacts[]>(FactsFile) : [],
            rounds,
            Directory.Exists(Screenshots) ? Directory.GetFiles(Screenshots, "*.png").Select(file => System.IO.Path.GetFileName(file)).Order().ToArray() : []);
    }
}
