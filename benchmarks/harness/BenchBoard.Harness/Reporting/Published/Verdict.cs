namespace BenchBoard.Harness.Reporting.Published;

/// <summary>A yes or no of the report: whether an app still works offline after its load.</summary>
/// <param name="State">Whether the answer is pending, missing or measured.</param>
/// <param name="Value">The answer, null unless measured.</param>
public sealed record Verdict(FigureState State, bool? Value);
