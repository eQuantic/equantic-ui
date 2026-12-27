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

    /// <summary>Writes what one app gave in one round, as soon as it ends.</summary>
    public void WriteRound<T>(int round, string app, T result) =>
        _json.Write(System.IO.Path.Combine(Rounds, $"round-{round:00}-{app}.json"), result);

    /// <summary>What every round gave, in the order of the rounds.</summary>
    public IReadOnlyList<T> ReadRounds<T>() =>
        Directory.Exists(Rounds) ? Directory.GetFiles(Rounds, "round-*.json").Order().Select(_json.Read<T>).ToArray() : [];

    public void WriteRun(RunMetadata metadata) => _json.Write(RunFile, metadata);

    /// <summary>
    /// Says where the run's report is, and prints it whole when it is not <paramref name="published"/>: on a runner the log is
    /// where a quick run is read.
    /// </summary>
    public void SayWhereTheReportIs(string? published)
    {
        Console.WriteLine($"Report: {published ?? ReportFile}");
        if (published is null) Console.WriteLine(File.ReadAllText(ReportFile));
    }

    /// <summary>Everything the folder holds, read back: what the report writer works from.</summary>
    public RunData Load()
    {
        return new RunData(
            _json.Read<RunMetadata>(RunFile),
            File.Exists(ParityFile) ? _json.Read<ParityResult>(ParityFile) : null,
            File.Exists(EnvironmentFile) ? _json.Read<EnvironmentInfo>(EnvironmentFile) : null,
            File.Exists(FactsFile) ? _json.Read<AppFacts[]>(FactsFile) : [],
            ReadRounds<RoundResult>(),
            Directory.Exists(Screenshots) ? Directory.GetFiles(Screenshots, "*.png").Select(file => System.IO.Path.GetFileName(file)).Order().ToArray() : []);
    }
}
