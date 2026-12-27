using BenchBoard.Harness.Results;

namespace BenchBoard.Harness.Reporting.Published;

/// <summary>Which run the report is: every member is null when no run is published.</summary>
/// <param name="Id">The run's id, which names its folder.</param>
/// <param name="StartedAt">When the run started.</param>
/// <param name="Commit">The eQuantic.UI commit it measured.</param>
/// <param name="Release">The release tag of that commit, null when it was not a release.</param>
/// <param name="Quick">Whether it was a smoke run, which is never published.</param>
/// <param name="Rounds">The rounds, the warm-up included.</param>
/// <param name="DetailRounds">The rounds that measured the interactions and the memory.</param>
/// <param name="Seed">The seed the framework order was drawn from.</param>
/// <param name="Machine">The machine, as <c>ENVIRONMENT.md</c> names it.</param>
/// <param name="Folder">The run's raw data, relative to <c>benchmarks/</c>.</param>
public sealed record RunFacts(
    string? Id,
    DateTimeOffset? StartedAt,
    string? Commit,
    string? Release,
    bool? Quick,
    int? Rounds,
    int? DetailRounds,
    ulong? Seed,
    string? Machine,
    string? Folder)
{
    /// <summary>The facts of a run, or of none.</summary>
    public static RunFacts Of(RunMetadata? run, EnvironmentInfo? environment, string? folder) => new(
        run?.RunId,
        run?.StartedAt,
        run?.Commit,
        run?.ReleaseTag,
        run?.Quick,
        run?.Rounds,
        run?.DetailRounds,
        run?.Seed,
        environment is null ? null : $"{environment.Runner}: {environment.Cpu}, {environment.Cores} cores, {environment.RamBytes / (1024L * 1024 * 1024)} GB, {environment.Os}",
        run is null ? null : folder);
}
