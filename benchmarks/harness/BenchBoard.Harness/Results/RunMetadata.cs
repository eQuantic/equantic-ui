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
    IReadOnlyDictionary<string, IReadOnlyList<string>> Orders);
