namespace BenchBoard.Harness.Results;

/// <summary>A run read back from its folder: its raw JSON, as the report writer receives it.</summary>
public sealed record RunData(
    RunMetadata Metadata,
    ParityResult? Parity,
    EnvironmentInfo? Environment,
    IReadOnlyList<AppFacts> Facts,
    IReadOnlyList<RoundResult> Rounds,
    IReadOnlyList<string> Screenshots);
