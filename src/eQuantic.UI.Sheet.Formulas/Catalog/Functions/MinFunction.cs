using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>MIN</c>: the least number its arguments hold, 0 when they hold none.</summary>
internal static class MinFunction
{
    public static FormulaFunction Create() =>
        new("MIN", [new FormulaParameter("number1", Reading: FormulaReading.Values), new FormulaParameter("number2", Optional: true, Repeating: true, Reading: FormulaReading.Values)], Evaluate, FormulaCategory.Statistics)
        {
            LocalName = () => FormulaNames.MIN,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var found = false;
        var least = 0.0;
        for (var i = 0; i < args.Count; i++)
        {
            args.EachNumber(i, (number, _) =>
            {
                if (!found || number < least) least = number;
                found = true;
            });
        }
        return SheetValue.FromNumber(least);
    }
}
