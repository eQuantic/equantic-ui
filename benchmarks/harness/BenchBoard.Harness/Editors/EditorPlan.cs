using BenchBoard.Harness.Cli;

namespace BenchBoard.Harness.Editors;

/// <summary>How much a run of the editors measures. Every round measures everything, and the first is the warm-up.</summary>
/// <param name="Rounds">The rounds, the warm-up among them.</param>
/// <param name="Texts">How many times a round types its text in each document.</param>
public sealed record EditorPlan(int Rounds, int Texts)
{
    public static EditorPlan For(RunOptions options)
    {
        var baseline = options.Quick ? new EditorPlan(2, 1) : new EditorPlan(16, 3);
        return baseline with { Rounds = options.Rounds ?? baseline.Rounds, Texts = options.Repetitions ?? baseline.Texts };
    }
}
