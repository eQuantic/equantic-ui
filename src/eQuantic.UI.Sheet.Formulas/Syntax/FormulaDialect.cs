using System.Globalization;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// The punctuation a formula is written in (#989): the decimal separator, the separator between a call's arguments and
/// the words for true and false. A cell holds a formula in Excel's own form (<see cref="Excel"/>), and the person types
/// and reads it in the culture's, which the calculator builds from the page's culture when it reads or shows an entry.
/// A dialect holds its four strings and no culture: only <c>CultureInfo.CurrentCulture</c> is read in the browser, inline.
/// </summary>
internal sealed class FormulaDialect
{
    public FormulaDialect(string decimalSeparator, string listSeparator, string trueWord, string falseWord)
    {
        DecimalSeparator = decimalSeparator;
        ListSeparator = listSeparator;
        TrueWord = trueWord;
        FalseWord = falseWord;
    }

    /// <summary>Excel's own form, the one a cell stores and OOXML writes: <c>.</c>, <c>,</c>, TRUE and FALSE.</summary>
    public static FormulaDialect Excel { get; } = new(".", ",", "TRUE", "FALSE");

    /// <summary>The form the person types in and reads: the page's culture's decimal separator and list separator, read
    /// now, and the words for true and false the sheet's <paramref name="words"/> read, written in capitals as Excel writes
    /// them. A culture whose list separator IS its decimal separator (.NET's en-PT writes a comma for both) separates
    /// arguments with a semicolon, as Excel does where the two would collide: <c>=SUM(1,5;2)</c>, never an ambiguous
    /// <c>=SUM(1,5,2)</c>.</summary>
    public static FormulaDialect OfTheCulture(SheetValueReader words)
    {
        var decimalSeparator = CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator;
        var listSeparator = CultureInfo.CurrentCulture.TextInfo.ListSeparator;
        if (listSeparator == decimalSeparator) listSeparator = ";";
        return new(decimalSeparator, listSeparator, words.TrueWord.ToUpperInvariant(), words.FalseWord.ToUpperInvariant());
    }

    public string DecimalSeparator { get; }

    public string ListSeparator { get; }

    public string TrueWord { get; }

    public string FalseWord { get; }
}
