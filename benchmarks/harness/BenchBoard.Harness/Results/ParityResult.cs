namespace BenchBoard.Harness.Results;

/// <summary>The outcome of the parity check: the steps each framework showed, and every step where they differ.</summary>
public sealed record ParityResult(
    IReadOnlyDictionary<string, IReadOnlyList<ParityStepResult>> Frameworks,
    IReadOnlyList<string> Differences)
{
    public bool Passed => Differences.Count == 0;
}
