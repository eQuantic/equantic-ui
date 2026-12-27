using BenchBoard.Harness.Cli;

namespace BenchBoard.Harness.Results;

/// <summary>What a run was: when, of which commit, with how many rounds, and in which mode.</summary>
public sealed record RunMetadata(
    string RunId,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt,
    string Commit,
    string? ReleaseTag,
    bool Quick,
    int Rounds,
    int DetailRounds,
    ulong Seed,
    IReadOnlyList<string> Frameworks,
    IReadOnlyDictionary<string, IReadOnlyList<string>> Orders)
{
    /// <summary>The file of a run that starts now, named after the moment and the commit.</summary>
    public static RunMetadata Start(RunOptions options, int rounds, int detailRounds, IReadOnlyList<string> apps)
    {
        var started = DateTimeOffset.UtcNow;
        return new RunMetadata($"{started:yyyyMMdd-HHmmss}-{options.Commit[..Math.Min(8, options.Commit.Length)]}", started, null, options.Commit,
            options.ReleaseTag, options.Quick, rounds, detailRounds, options.Seed, apps, new Dictionary<string, IReadOnlyList<string>>());
    }
}
