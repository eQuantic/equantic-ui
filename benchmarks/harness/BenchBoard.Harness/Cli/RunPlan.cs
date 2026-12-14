namespace BenchBoard.Harness.Cli;

/// <summary>
/// How much a run measures. The main matrix is 15 counted rounds after one warm-up round, with the click
/// latencies, the heap and the per-session memory in three of them; a quick run is two rounds and a few
/// repetitions, enough to see that the whole chain works and never enough to publish.
/// </summary>
public sealed record RunPlan(int Rounds, int DetailRounds, int Repetitions, IReadOnlyList<int> Sessions, int NavigationCycles)
{
    public static RunPlan For(RunOptions options)
    {
        var baseline = options.Quick
            ? new RunPlan(2, 1, 5, [1, 3], 3)
            : new RunPlan(16, 3, 30, [1, 10, 50], 10);
        return baseline with
        {
            Rounds = options.Rounds ?? baseline.Rounds,
            DetailRounds = options.DetailRounds ?? baseline.DetailRounds,
            Repetitions = options.Repetitions ?? baseline.Repetitions,
            Sessions = options.Sessions is null ? baseline.Sessions : options.Sessions.Split(',').Select(int.Parse).ToArray(),
        };
    }

    /// <summary>The interaction, heap and session measurements run in the rounds right after the warm-up.</summary>
    public bool HasDetail(int round) => round > 1 && round <= 1 + DetailRounds;
}
