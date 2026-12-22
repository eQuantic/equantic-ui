using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>AND</c>: true when every truth its arguments hold is true; <c>#VALUE!</c> when they hold none.</summary>
internal static class AndFunction
{
    public static FormulaFunction Create() =>
        new("AND", [new FormulaParameter("logical1", Reading: FormulaReading.Values), new FormulaParameter("logical2", Optional: true, Repeating: true, Reading: FormulaReading.Values)], Evaluate, FormulaCategory.Logic)
        {
            LocalName = () => FormulaNames.AND,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var any = false;
        var all = true;
        for (var i = 0; i < args.Count; i++)
        {
            foreach (var run in args.TruthRuns(i))
            {
                any = true;
                if (run.Value.Number == 0) all = false;
            }
        }
        return any ? SheetValue.FromBoolean(all) : SheetValue.FromError(SheetError.Value);
    }
}
