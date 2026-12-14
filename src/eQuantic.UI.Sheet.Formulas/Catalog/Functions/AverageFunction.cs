using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>AVERAGE</c>: the mean of every number its arguments hold; <c>#DIV/0!</c> when they hold none.</summary>
internal static class AverageFunction
{
    public static FormulaFunction Create() =>
        new("AVERAGE", [new FormulaParameter("number1"), new FormulaParameter("number2", Optional: true, Repeating: true)], Evaluate, FormulaCategory.Statistics);

    private static SheetValue Evaluate(FormulaArguments args)
    {
        var total = 0.0;
        var count = 0;
        for (var i = 0; i < args.Count; i++)
        {
            foreach (var number in args.Numbers(i))
            {
                total += number;
                count++;
            }
        }
        return count == 0 ? SheetValue.FromError(SheetError.DivideByZero) : SheetValue.FromNumber(total / count);
    }
}
