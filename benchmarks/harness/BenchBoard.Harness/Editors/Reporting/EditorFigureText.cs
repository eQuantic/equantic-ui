using System.Globalization;
using BenchBoard.Harness.Reporting;
using BenchBoard.Harness.Reporting.Published;

namespace BenchBoard.Harness.Editors.Reporting;

/// <summary>A figure of the editors' report in the words of its cell.</summary>
public static class EditorFigureText
{
    public static string Of(Figure figure) => figure.State switch
    {
        FigureState.Pending => Placeholder.Token,
        FigureState.Missing => "no data",
        FigureState.Failed => $"failed ({figure.Failed} of {figure.Of})",
        _ => Number(figure.Value!.Value, figure.Unit),
    };

    private static string Number(double value, FigureUnit unit) => unit switch
    {
        FigureUnit.Bytes when value >= 1024 * 1024 => Write(value / (1024 * 1024), "N1", " MB"),
        FigureUnit.Bytes => Write(value / 1024, "N1", " KB"),
        // Under a hundred the tenth is a difference a reader can weigh, and over it the tenth is noise.
        FigureUnit.Milliseconds => Write(value, value < 100 ? "N1" : "N0", " ms"),
        FigureUnit.Percent => Write(value, "N1", "%"),
        FigureUnit.Count => Write(value, "N0", ""),
        _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "No row of the editors' report is in this unit."),
    };

    private static string Write(double value, string format, string unit) => value.ToString(format, CultureInfo.InvariantCulture) + unit;
}
