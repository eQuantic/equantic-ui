using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>MAXIFS</c>: the largest number that stands where every criteria of its pairs is met, 0 when there is none.</summary>
internal static class MaxIfsFunction
{
    public static FormulaFunction Create() =>
        new("MAXIFS", [new FormulaParameter("max_range", Reading: FormulaReading.Values),
            new FormulaParameter("criteria_range1", Repeating: true, Reading: FormulaReading.Values),
            new FormulaParameter("criteria1", Repeating: true)], Evaluate, FormulaCategory.Statistics)
        {
            LocalName = () => FormulaNames.MAXIFS,
        };

    private static FormulaOperand Evaluate(FormulaArguments args) => FormulaConditions.OfPairs(args).Largest();
}
