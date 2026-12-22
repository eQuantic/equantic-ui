using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>SUM</c>: the sum of every number its arguments hold. Texts, booleans and empty cells of a range are skipped; the same written in the call are read as numbers.</summary>
internal static class SumFunction
{
    public static FormulaFunction Create() =>
        new("SUM", [new FormulaParameter("number1", Reading: FormulaReading.Values), new FormulaParameter("number2", Optional: true, Repeating: true, Reading: FormulaReading.Values)], Evaluate, FormulaCategory.Math)
        {
            LocalName = () => FormulaNames.SUM,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var total = 0.0;
        for (var i = 0; i < args.Count; i++)
            foreach (var run in args.NumberRuns(i)) total += run.Value.Number * run.Times;
        return SheetValue.FromNumber(total);
    }
}
