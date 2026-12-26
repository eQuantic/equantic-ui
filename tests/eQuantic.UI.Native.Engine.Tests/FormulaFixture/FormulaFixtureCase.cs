using System.Globalization;
using System.Text.RegularExpressions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// One case of <c>formulas.fixture.tsv</c> (#989): what it pins, the formula under test with <c>{row}</c> standing for
/// the case's own row of the workbook (<c>{row+2}</c> and <c>{row-1}</c> for a row below or above it), the cells the
/// formula reads, a note, and the row (1-based) the case is written into. A formula between braces (<c>{=SUM(…)}</c>, as
/// Excel shows one) is entered as an array: Excel reads a plain formula of a file by the rules from before dynamic arrays,
/// where a range under an operator is one value of it, and an array formula as it reads one typed today.
/// </summary>
internal sealed partial record FormulaFixtureCase(string Id, string Formula, IReadOnlyList<FormulaFixtureInput> Inputs, string Note, int Row)
{
    /// <summary>Whether the workbook holds the formula as an array one.</summary>
    public bool IsArray => Formula.StartsWith("{=", StringComparison.Ordinal);

    /// <summary>The formula as it is written into the case's row of the workbook, without the braces of an array one.</summary>
    public string WrittenFormula => Written(IsArray ? Formula[1..^1] : Formula);

    /// <summary>An input's text as it is written into the case's row: a formula's <c>{row}</c> is the row.</summary>
    public string WrittenInput(int index) => Written(Inputs[index].Text);

    /// <summary>A text with every <c>{row}</c>, <c>{row+N}</c> and <c>{row-N}</c> in it replaced by a row number.</summary>
    public string Written(string text) => RowMark().Replace(text, mark =>
    {
        var offset = mark.Groups[2].Success ? int.Parse(mark.Groups[2].Value, CultureInfo.InvariantCulture) : 0;
        return (Row + (mark.Groups[1].Value == "-" ? -offset : offset)).ToString(CultureInfo.InvariantCulture);
    });

    [GeneratedRegex(@"\{row(?:([+-])(\d+))?\}")]
    private static partial Regex RowMark();
}
