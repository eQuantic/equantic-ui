using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>OR</c>: true when any truth its arguments hold is true; <c>#VALUE!</c> when they hold none.</summary>
internal static class OrFunction
{
    public static FormulaFunction Create() =>
        new("OR", [new FormulaParameter("logical1", Reading: FormulaReading.Values), new FormulaParameter("logical2", Optional: true, Repeating: true, Reading: FormulaReading.Values)], Evaluate, FormulaCategory.Logic)
        {
            LocalName = () => FormulaNames.OR,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var any = false;
        var some = false;
        for (var i = 0; i < args.Count; i++)
        {
            foreach (var run in args.TruthRuns(i))
            {
                any = true;
                if (run.Value.Number != 0) some = true;
            }
        }
        return any ? SheetValue.FromBoolean(some) : SheetValue.FromError(SheetError.Value);
    }
}
