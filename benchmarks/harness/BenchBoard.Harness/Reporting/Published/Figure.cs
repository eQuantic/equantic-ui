namespace BenchBoard.Harness.Reporting.Published;

/// <summary>
/// A number of the report with its unit. The value is the raw figure (bytes are bytes, never KB) so that a reader
/// formats it in its own language, and is null unless the figure was measured. <paramref name="Failed"/> and
/// <paramref name="Of"/> count the loads behind a headline figure when some of them failed, and are null otherwise.
/// </summary>
/// <param name="State">Whether the figure is pending, missing, failed or measured.</param>
/// <param name="Value">The figure, in <paramref name="Unit"/>.</param>
/// <param name="Unit">The unit of <paramref name="Value"/>.</param>
/// <param name="Failed">How many of the loads behind the figure failed, when any did.</param>
/// <param name="Of">How many loads there were, when any failed.</param>
public sealed record Figure(FigureState State, double? Value, FigureUnit Unit, int? Failed = null, int? Of = null);
