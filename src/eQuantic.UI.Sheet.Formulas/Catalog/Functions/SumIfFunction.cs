using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>SUMIF</c>: the sum of the numbers that stand where the range meets the criteria. The sum range is read in the
/// range's shape from its own first cell, whatever its own size.</summary>
internal static class SumIfFunction
{
    public static FormulaFunction Create() =>
        new("SUMIF", [new FormulaParameter("range", Reading: FormulaReading.Values),
            new FormulaParameter("criteria"),
            new FormulaParameter("sum_range", Optional: true, Reading: FormulaReading.Values)], Evaluate, FormulaCategory.Math)
        {
            LocalName = () => FormulaNames.SUMIF,
            ShapedLikeFirst = 2,
        };

    private static FormulaOperand Evaluate(FormulaArguments args) => FormulaConditions.OfRange(args).Sum();
}
