using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>MINIFS</c>: the smallest number that stands where every criteria of its pairs is met, 0 when there is
/// none.</summary>
internal static class MinIfsFunction
{
    public static FormulaFunction Create() =>
        new("MINIFS", [new FormulaParameter("min_range", Reading: FormulaReading.Values),
            new FormulaParameter("criteria_range1", Repeating: true, Reading: FormulaReading.Values),
            new FormulaParameter("criteria1", Repeating: true)], Evaluate, FormulaCategory.Statistics)
        {
            LocalName = () => FormulaNames.MINIFS,
        };

    private static FormulaOperand Evaluate(FormulaArguments args) => FormulaConditions.OfPairs(args).Smallest();
}
