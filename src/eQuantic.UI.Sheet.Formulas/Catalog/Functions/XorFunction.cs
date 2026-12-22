using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>XOR</c>: true when an odd number of the truths its arguments hold are true; <c>#VALUE!</c> when they hold
/// none. A text written in the call that is no boolean counts for nothing, where <c>AND</c> and <c>OR</c> refuse it.</summary>
internal static class XorFunction
{
    public static FormulaFunction Create() =>
        new("XOR", [new FormulaParameter("logical1", Reading: FormulaReading.Values), new FormulaParameter("logical2", Optional: true, Repeating: true, Reading: FormulaReading.Values)], Evaluate, FormulaCategory.Logic)
        {
            LocalName = () => FormulaNames.XOR,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var truths = args.AllTruths();
        if (truths.Count == 0) return SheetValue.FromError(SheetError.Value);
        return SheetValue.FromBoolean(truths.Count(run => run.Value.Number != 0 && run.Times % 2 != 0) % 2 != 0);
    }
}
