namespace BenchBoard.Harness.Editors.Reporting;

/// <summary>A section of the report: its title, what its figures are, and its rows.</summary>
public sealed record EditorSection(string Title, string Explains, IReadOnlyList<EditorRow> Rows);
