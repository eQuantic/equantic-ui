namespace BenchBoard.Harness.Reporting;

/// <summary>
/// Turns a figure into the words of a cell. With no run behind the report every cell is the placeholder; with
/// a run, a figure that no round produced is written as a missing one, which a reader must not mistake for a
/// value that has not been measured yet.
/// </summary>
public sealed class Figures(RunSummary summary)
{
    private const string Missing = "no data";

    public string Bytes(double? bytes) => Cell(bytes, value => $"{value / 1024:N1} KB");

    public string Millis(double? millis) => Cell(millis, value => $"{value:N0} ms");

    public string Seconds(double? seconds) => Cell(seconds, value => $"{value:N0} s");

    public string Megabytes(double? bytes) => Cell(bytes, value => $"{value / (1024 * 1024):N1} MB");

    public string Kilobytes(double? bytes) => Cell(bytes, value => $"{value / 1024:N0} KB");

    public string Number(double? value, string format = "N0") => Cell(value, number => number.ToString(format, System.Globalization.CultureInfo.InvariantCulture));

    public string Text(string? text) => summary.IsEmpty ? Placeholder.Token : string.IsNullOrEmpty(text) ? Missing : text;

    public string Bool(bool? value, string yes, string no) => Cell(value is null ? null : value.Value ? 1.0 : 0.0, number => number == 1.0 ? yes : no);

    private string Cell(double? value, Func<double, string> format) =>
        summary.IsEmpty ? Placeholder.Token : value is null ? Missing : format(value.Value);
}
