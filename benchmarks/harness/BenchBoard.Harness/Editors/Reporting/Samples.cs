namespace BenchBoard.Harness.Editors.Reporting;

/// <summary>What one round gave a row of the report: its measurements, and why there are none when it failed.</summary>
public sealed record Samples(IReadOnlyList<double> Values, string? Error)
{
    public static Samples Of(double? value, string? error) => new(value is { } one ? [one] : [], error);
}
