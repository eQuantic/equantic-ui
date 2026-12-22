namespace BenchBoard.Harness.Reporting.Published;

/// <summary>The parity check: the steps compared, the differences found and whether the run passed it.</summary>
/// <param name="Steps">The steps each framework was driven through.</param>
/// <param name="Differences">The steps where a framework's DOM differed.</param>
/// <param name="Passed">Whether no step differed.</param>
public sealed record ParityFacts(Figure Steps, Figure Differences, Verdict Passed);
