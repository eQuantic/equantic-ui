using BenchBoard.Harness.Editors.Results;
using BenchBoard.Harness.Reporting;
using BenchBoard.Harness.Reporting.Published;

namespace BenchBoard.Harness.Editors.Reporting;

/// <summary>A row of the report: what it is called, what it takes from each counted round, and the figure all of them give.</summary>
/// <param name="Read">What one round measured for it.</param>
/// <param name="State">The one figure the measurements of every counted round are stated as.</param>
public sealed record EditorRow(string Label, FigureUnit Unit, Func<EditorRound, Samples> Read, Func<Distribution, double?> State);
