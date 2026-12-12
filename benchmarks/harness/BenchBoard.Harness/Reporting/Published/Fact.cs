namespace BenchBoard.Harness.Reporting.Published;

/// <summary>A value of the report that is words rather than a number: an encoding mix, a protocol, an outcome.</summary>
/// <param name="State">Whether the fact is pending, missing or measured.</param>
/// <param name="Text">The words, null unless measured.</param>
public sealed record Fact(FigureState State, string? Text);
