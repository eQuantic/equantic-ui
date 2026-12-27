using BenchBoard.Harness.Reporting.Published;

namespace BenchBoard.Harness.Editors.Reporting;

/// <summary>One of the editors a report compares.</summary>
/// <param name="Version">The version that was measured.</param>
/// <param name="Least">In how many rows its figure is the least.</param>
public sealed record EditorReportEntry(string Id, string Name, Fact Version, Figure Least);
