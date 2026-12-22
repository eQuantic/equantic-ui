using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>XOR</c>: true when an odd number of the truths its arguments hold are true; <c>#VALUE!</c> when they hold
/// none.</summary>
internal static class XorFunction
{
    public static FormulaFunction Create() =>
        new("XOR", [new FormulaParameter("logical1", Reading: FormulaReading.Values), new FormulaParameter("logical2", Optional: true, Repeating: true, Reading: FormulaReading.Values)], Evaluate, FormulaCategory.Logic)
        {
            LocalName = () => FormulaNames.XOR,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var any = false;
        var odd = false;
        for (var i = 0; i < args.Count; i++)
        {
            foreach (var run in args.TruthRuns(i))
            {
                any = true;
                if (run.Value.Number != 0 && run.Times % 2 != 0) odd = !odd;
            }
        }
        return any ? SheetValue.FromBoolean(odd) : SheetValue.FromError(SheetError.Value);
    }
}
