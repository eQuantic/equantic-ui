using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>SMALL</c>: the number that stands k-th from the smallest, k rounded down; <c>#NUM!</c> when there is no such
/// place.</summary>
internal static class SmallFunction
{
    public static FormulaFunction Create() =>
        new("SMALL", [new FormulaParameter("array", Reading: FormulaReading.Values),
            new FormulaParameter("k")], Evaluate, FormulaCategory.Statistics)
        {
            LocalName = () => FormulaNames.SMALL,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        return LargeFunction.Nth(args, false);
    }
}
