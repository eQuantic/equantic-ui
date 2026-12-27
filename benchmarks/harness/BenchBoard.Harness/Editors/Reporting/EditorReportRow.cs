using BenchBoard.Harness.Reporting.Published;

namespace BenchBoard.Harness.Editors.Reporting;

/// <summary>A row of the report with every editor's figure.</summary>
public sealed record EditorReportRow(string Label, FigureUnit Unit, IReadOnlyList<EditorFigure> Figures);
