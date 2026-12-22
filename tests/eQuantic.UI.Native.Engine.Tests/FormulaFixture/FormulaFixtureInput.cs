using System.Globalization;
using eQuantic.UI.Sheet;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// One input of a fixture case (#989), read from the fixture's text as its header says: a number, <c>TRUE</c>,
/// <c>FALSE</c>, an error's code, <c>d:</c> and an ISO date, <c>t:</c> and a text, <c>=</c> and a formula, or nothing for
/// a cell left empty. Any other word is a text.
/// </summary>
internal sealed record FormulaFixtureInput(FormulaFixtureInputKind Kind, string Text, double Number)
{
    /// <summary>The input a fixture's text stands for.</summary>
    public static FormulaFixtureInput Read(string text)
    {
        if (text.Length == 0) return new FormulaFixtureInput(FormulaFixtureInputKind.Empty, "", 0);
        if (text.StartsWith("t:", StringComparison.Ordinal)) return new FormulaFixtureInput(FormulaFixtureInputKind.Text, text[2..], 0);
        if (text.StartsWith('=')) return new FormulaFixtureInput(FormulaFixtureInputKind.Formula, text, 0);
        if (text.StartsWith("d:", StringComparison.Ordinal))
        {
            var date = DateTime.Parse(text[2..], CultureInfo.InvariantCulture, DateTimeStyles.None);
            return new FormulaFixtureInput(FormulaFixtureInputKind.Date, text, (date - SheetValue.Epoch).TotalDays);
        }
        if (text == "TRUE" || text == "FALSE") return new FormulaFixtureInput(FormulaFixtureInputKind.Boolean, text, text == "TRUE" ? 1 : 0);
        if (SheetValue.ErrorOf(text) != SheetError.None) return new FormulaFixtureInput(FormulaFixtureInputKind.Error, text, 0);
        if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
            return new FormulaFixtureInput(FormulaFixtureInputKind.Number, text, number);
        return new FormulaFixtureInput(FormulaFixtureInputKind.Text, text, 0);
    }

    /// <summary>Whether a date input carries a time of day, which a workbook shows with a time format.</summary>
    public bool HasTime => Kind == FormulaFixtureInputKind.Date && Text.Contains('T');
}
