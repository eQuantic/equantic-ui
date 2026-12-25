using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>SUMIFS</c>: the sum of the numbers that stand where every criteria of its pairs is met, the sum range and
/// theirs of one shape.</summary>
internal static class SumIfsFunction
{
    public static FormulaFunction Create() =>
        new("SUMIFS", [new FormulaParameter("sum_range", Reading: FormulaReading.Values),
            new FormulaParameter("criteria_range1", Repeating: true, Reading: FormulaReading.Values),
            new FormulaParameter("criteria1", Repeating: true)], Evaluate, FormulaCategory.Math)
        {
            LocalName = () => FormulaNames.SUMIFS,
        };

    private static FormulaOperand Evaluate(FormulaArguments args) => FormulaConditions.OfPairs(args).Sum();
}
