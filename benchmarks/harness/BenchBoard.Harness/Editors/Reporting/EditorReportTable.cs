namespace BenchBoard.Harness.Editors.Reporting;

/// <summary>A table of the report: its title, what its figures are, and its rows.</summary>
public sealed record EditorReportTable(string Title, string Explains, IReadOnlyList<EditorReportRow> Rows);
