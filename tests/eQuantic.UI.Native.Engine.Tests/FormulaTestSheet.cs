using eQuantic.UI.Sheet;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A sheet written as <c>formulas.fixture.tsv</c> writes a case's inputs: from C1 on, cells apart by <c>|</c> and rows by
/// <c>;</c>, <c>t:</c> before a text that would read as something else, <c>d:</c> before a date, <c>=""</c> an empty text,
/// <c>=0.1+0.2</c> the number it computes, and nothing for a cell that holds nothing.
/// </summary>
internal static class FormulaTestSheet
{
    public static FormulaTestSupport Of(string inputs)
    {
        var support = new FormulaTestSupport();
        var rows = inputs.Split(';');
        for (var row = 0; row < rows.Length; row++)
        {
            var cells = rows[row].Split('|');
            for (var col = 0; col < cells.Length; col++)
            {
                var cell = new CellRef(row, col + 2);
                var input = cells[col];
                if (input.Length == 0) continue;
                if (input.StartsWith("t:", StringComparison.Ordinal))
                    support.Document.SetValue(cell, input[2..], SheetValue.FromText(input[2..]));
                else if (input == "=\"\"") support.Document.SetValue(cell, input, SheetValue.FromText(""));
                else if (input == "=0.1+0.2") support.Document.SetValue(cell, input, SheetValue.FromNumber(0.1 + 0.2));
                else support.Has((cell.ToA1(), input.StartsWith("d:", StringComparison.Ordinal) ? input[2..] : input));
            }
        }
        return support;
    }

    /// <summary>The value an expectation written in an attribute stands for: a number, a boolean, an error's code or a
    /// text.</summary>
    public static SheetValue Value(object expected) => expected switch
    {
        double number => SheetValue.FromNumber(number),
        int number => SheetValue.FromNumber(number),
        bool truth => SheetValue.FromBoolean(truth),
        string code when SheetValue.ErrorOf(code) != SheetError.None => SheetValue.FromError(SheetValue.ErrorOf(code)),
        string text => SheetValue.FromText(text),
        _ => throw new ArgumentException("An expectation is a number, a boolean, an error or a text."),
    };
}
