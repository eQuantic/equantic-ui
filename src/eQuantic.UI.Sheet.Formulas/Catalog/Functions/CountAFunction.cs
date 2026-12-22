using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>COUNTA</c>: how many of its arguments hold anything, errors and empty texts included.</summary>
internal static class CountAFunction
{
    public static FormulaFunction Create() =>
        new("COUNTA", [new FormulaParameter("value1", Reading: FormulaReading.Values), new FormulaParameter("value2", Optional: true, Repeating: true, Reading: FormulaReading.Values)], Evaluate, FormulaCategory.Statistics)
        {
            LocalName = () => FormulaNames.COUNTA,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var count = 0.0;
        for (var i = 0; i < args.Count; i++)
            foreach (var run in args.Runs(i)) count += run.Times;
        return SheetValue.FromNumber(count);
    }
}
