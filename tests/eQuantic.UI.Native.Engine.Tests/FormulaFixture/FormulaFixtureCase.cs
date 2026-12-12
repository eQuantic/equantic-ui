namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// One case of <c>formulas.fixture.tsv</c> (#989): what it pins, the formula under test with <c>{row}</c> standing for
/// the case's own row of the workbook, the cells the formula reads, a note, and the row (1-based) the case is written into.
/// </summary>
internal sealed record FormulaFixtureCase(string Id, string Formula, IReadOnlyList<FormulaFixtureInput> Inputs, string Note, int Row)
{
    /// <summary>The formula as it is written into the case's row of the workbook.</summary>
    public string WrittenFormula => Formula.Replace("{row}", Row.ToString(System.Globalization.CultureInfo.InvariantCulture));

    /// <summary>An input's text as it is written into the case's row: a formula's <c>{row}</c> is the row.</summary>
    public string WrittenInput(int index) => Inputs[index].Text.Replace("{row}", Row.ToString(System.Globalization.CultureInfo.InvariantCulture));
}
