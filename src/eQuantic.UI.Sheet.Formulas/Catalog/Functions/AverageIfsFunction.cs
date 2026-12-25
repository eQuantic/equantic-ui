using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>AVERAGEIFS</c>: the mean of the numbers that stand where every criteria of its pairs is met;
/// <c>#DIV/0!</c> when there are none.</summary>
internal static class AverageIfsFunction
{
    public static FormulaFunction Create() =>
        new("AVERAGEIFS", [new FormulaParameter("average_range", Reading: FormulaReading.Values),
            new FormulaParameter("criteria_range1", Repeating: true, Reading: FormulaReading.Values),
            new FormulaParameter("criteria1", Repeating: true)], Evaluate, FormulaCategory.Statistics)
        {
            LocalName = () => FormulaNames.AVERAGEIFS,
        };

    private static FormulaOperand Evaluate(FormulaArguments args) => FormulaConditions.OfPairs(args).Mean();
}
