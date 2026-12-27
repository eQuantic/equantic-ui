using BenchBoard.Harness.Reporting.Published;

namespace BenchBoard.Harness.Editors.Reporting;

/// <summary>
/// The editors' report: <c>REPORT.json</c> is this record and <c>REPORT.md</c> is this record in words, so neither can say
/// what the other does not.
/// </summary>
/// <param name="Schema">The shape's version, which moves when a member is renamed or removed.</param>
/// <param name="State">Pending when no run is behind the file, measured when one is.</param>
/// <param name="Setup">The labelled setup, or null for the main one.</param>
/// <param name="StatesCompared">How many states the check before the run compared in each editor.</param>
/// <param name="Rows">How many rows the tables have.</param>
public sealed record EditorReport(
    int Schema,
    FigureState State,
    RunFacts Run,
    string? Setup,
    ProfileFacts Profile,
    IReadOnlyList<EditorReportEntry> Editors,
    Figure StatesCompared,
    int Rows,
    IReadOnlyList<EditorReportTable> Tables);
