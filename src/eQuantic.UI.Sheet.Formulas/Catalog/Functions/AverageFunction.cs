using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>AVERAGE</c>: the mean of every number its arguments hold; <c>#DIV/0!</c> when they hold none.</summary>
internal static class AverageFunction
{
    public static FormulaFunction Create() =>
        new("AVERAGE", [new FormulaParameter("number1", Reading: FormulaReading.Values), new FormulaParameter("number2", Optional: true, Repeating: true, Reading: FormulaReading.Values)], Evaluate, FormulaCategory.Statistics)
        {
            LocalName = () => FormulaNames.AVERAGE,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var total = 0.0;
        var count = 0.0;
        for (var i = 0; i < args.Count; i++)
        {
            foreach (var run in args.NumberRuns(i))
            {
                total += run.Value.Number * run.Times;
                count += run.Times;
            }
        }
        return count == 0 ? SheetValue.FromError(SheetError.DivideByZero) : SheetValue.FromNumber(total / count);
    }
}
