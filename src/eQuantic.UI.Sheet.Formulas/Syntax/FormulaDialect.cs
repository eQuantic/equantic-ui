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

    public string DecimalSeparator { get; }

    public string ListSeparator { get; }

    public string TrueWord { get; }

    public string FalseWord { get; }
}
