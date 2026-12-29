using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>AVERAGEIF</c>: the mean of the numbers that stand where the range meets the criteria, the average range
/// read as <c>SUMIF</c> reads its sum range; <c>#DIV/0!</c> when there are none.</summary>
internal static class AverageIfFunction
{
    public static FormulaFunction Create() =>
        new("AVERAGEIF", [new FormulaParameter("range", Reading: FormulaReading.Values),
            new FormulaParameter("criteria"),
            new FormulaParameter("average_range", Optional: true, Reading: FormulaReading.Values)], Evaluate, FormulaCategory.Statistics)
        {
            LocalName = () => FormulaNames.AVERAGEIF,
            ShapedLikeFirst = 2,
        };

    private static FormulaOperand Evaluate(FormulaArguments args) => FormulaConditions.OfRange(args).Mean();
}
