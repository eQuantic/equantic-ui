using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>MAX</c>: the greatest number its arguments hold, 0 when they hold none.</summary>
internal static class MaxFunction
{
    public static FormulaFunction Create() =>
        new("MAX", [new FormulaParameter("number1", Reading: FormulaReading.Values), new FormulaParameter("number2", Optional: true, Repeating: true, Reading: FormulaReading.Values)], Evaluate, FormulaCategory.Statistics)
        {
            LocalName = () => FormulaNames.MAX,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var found = false;
        var greatest = 0.0;
        for (var i = 0; i < args.Count; i++)
        {
            foreach (var run in args.NumberRuns(i))
            {
                var number = run.Value.Number;
                if (!found || number > greatest) greatest = number;
                found = true;
            }
        }
        return SheetValue.FromNumber(greatest);
    }
}
