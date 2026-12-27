using BenchBoard.Harness.Editors.Results;
using BenchBoard.Harness.Frameworks;
using BenchBoard.Harness.Reporting;
using BenchBoard.Harness.Reporting.Published;

namespace BenchBoard.Harness.Editors.Reporting;

/// <summary>
/// Makes the report of a run, or of none. The first round is the warm-up and is not counted. A measurement that failed gives
/// no number and is counted beside the figure, so a reader sees that there is one.
/// </summary>
public sealed class EditorReportBuilder(EditorCatalog catalog)
{
    public const int Schema = 1;

    /// <param name="data">The run, or null before any was published.</param>
    /// <param name="folder">Where its raw data is, relative to <c>benchmarks/editors/</c>.</param>
    public EditorReport Build(EditorRunData? data, string? folder)
    {
        var tables = new EditorSections().All
            .Select(section => new EditorReportTable(section.Title, section.Explains, section.Rows.Select(row => Row(row, data)).ToArray()))
            .ToArray();
        var rows = tables.SelectMany(table => table.Rows).ToArray();
        return new EditorReport(
            Schema,
            data is null ? FigureState.Pending : FigureState.Measured,
            RunFacts.Of(data?.Metadata, data?.Environment, folder),
            data?.Facts.Setup,
            ProfileFacts.Of(NetworkProfile.Weak4G),
            catalog.All.Select(editor => new EditorReportEntry(editor.Id, editor.Name,
                Version(editor.Id, data),
                Count(data, rows.Count(row => row.Figures.Any(figure => figure.Editor == editor.Id && figure.Least))))).ToArray(),
            Count(data, data?.Parity.States.Values.Max(states => states.Count)),
            rows.Length,
            tables);
    }

    private static Fact Version(string editor, EditorRunData? data)
    {
        if (data is null) return new Fact(FigureState.Pending, null);
        var version = data.Facts.Editors.SingleOrDefault(facts => facts.Editor == editor)?.Version;
        return new Fact(version is null ? FigureState.Missing : FigureState.Measured, version);
    }

    private static Figure Count(EditorRunData? data, int? count) =>
        data is null ? new Figure(FigureState.Pending, null, FigureUnit.Count) : new Figure(FigureState.Measured, count, FigureUnit.Count);

    private EditorReportRow Row(EditorRow row, EditorRunData? data)
    {
        var figures = catalog.All.Select(editor => (editor.Id, Figure: Figure(row, editor.Id, data))).ToArray();
        // As a reader sees them: two figures written alike are a tie, whatever their last digits say.
        var measured = figures.Where(figure => figure.Figure.State == FigureState.Measured).ToArray();
        var least = measured.Length == 0 ? null : EditorFigureText.Of(measured.MinBy(figure => figure.Figure.Value).Figure);
        var tie = measured.All(figure => EditorFigureText.Of(figure.Figure) == least);
        return new EditorReportRow(row.Label, row.Unit, figures.Select(figure => new EditorFigure(figure.Id, figure.Figure,
            !tie && figure.Figure.State == FigureState.Measured && EditorFigureText.Of(figure.Figure) == least)).ToArray());
    }

    private static Figure Figure(EditorRow row, string editor, EditorRunData? data)
    {
        if (data is null) return new Figure(FigureState.Pending, null, row.Unit);
        var rounds = data.Rounds.Where(round => round.Editor == editor && !round.WarmUp).Select(row.Read).ToArray();
        var failed = rounds.Count(round => round.Error is not null);
        var value = row.State(new Distribution(rounds.SelectMany(round => round.Values)));
        return (value, failed) switch
        {
            (null, 0) => new Figure(FigureState.Missing, null, row.Unit),
            (null, _) => new Figure(FigureState.Failed, null, row.Unit, failed, rounds.Length),
            (_, 0) => new Figure(FigureState.Measured, value, row.Unit),
            _ => new Figure(FigureState.Measured, value, row.Unit, failed, rounds.Length),
        };
    }
}
