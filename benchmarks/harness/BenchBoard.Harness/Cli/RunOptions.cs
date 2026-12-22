namespace BenchBoard.Harness.Cli;

/// <summary>What <c>run.sh</c> asks of the harness. A quick run is for smoke tests: few rounds, and it is never published.</summary>
public sealed record RunOptions
{
    public string Command { get; init; } = "run";
    public string Repository { get; init; } = Directory.GetCurrentDirectory();
    public string Artifacts { get; init; } = "";
    public string Out { get; init; } = "";
    public string Commit { get; init; } = "unknown";
    public string? ReleaseTag { get; init; }
    public bool Quick { get; init; }
    public bool Publish { get; init; }
    public int ProxyPort { get; init; } = 8443;
    public ulong Seed { get; init; } = 20260101;
    public int? Rounds { get; init; }
    public int? DetailRounds { get; init; }
    public int? Repetitions { get; init; }
    public string? Sessions { get; init; }
    public string? Frameworks { get; init; }
    public IReadOnlyDictionary<string, double> BuildSeconds { get; init; } = new Dictionary<string, double>();

    public static RunOptions Parse(string[] args)
    {
        var hasCommand = args.Length > 0 && !args[0].StartsWith("--", StringComparison.Ordinal);
        var options = new RunOptions { Command = hasCommand ? args[0] : "run" };
        var build = new Dictionary<string, double>();
        for (var i = hasCommand ? 1 : 0; i < args.Length; i++)
        {
            string Next() => i + 1 < args.Length ? args[++i] : throw new ArgumentException($"{args[i]} needs a value.");
            options = args[i] switch
            {
                "--repo" => options with { Repository = Path.GetFullPath(Next()) },
                "--artifacts" => options with { Artifacts = Path.GetFullPath(Next()) },
                "--out" => options with { Out = Path.GetFullPath(Next()) },
                "--commit" => options with { Commit = Next() },
                "--tag" => options with { ReleaseTag = Next() },
                "--quick" => options with { Quick = true },
                "--publish" => options with { Publish = true },
                "--proxy-port" => options with { ProxyPort = int.Parse(Next()) },
                "--seed" => options with { Seed = ulong.Parse(Next()) },
                "--rounds" => options with { Rounds = int.Parse(Next()) },
                "--detail-rounds" => options with { DetailRounds = int.Parse(Next()) },
                "--repetitions" => options with { Repetitions = int.Parse(Next()) },
                "--sessions" => options with { Sessions = Next() },
                "--frameworks" => options with { Frameworks = Next() },
                "--build-seconds" => AddBuild(options, build, Next()),
                _ => throw new ArgumentException($"Unknown argument '{args[i]}'."),
            };
        }

        return options;
    }

    private static RunOptions AddBuild(RunOptions options, Dictionary<string, double> build, string pair)
    {
        var parts = pair.Split('=', 2);
        build[parts[0]] = double.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
        return options with { BuildSeconds = new Dictionary<string, double>(build) };
    }
}
