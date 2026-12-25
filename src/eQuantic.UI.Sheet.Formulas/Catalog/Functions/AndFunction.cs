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
        var truths = args.AllTruths();
        if (truths.Count == 0) return SheetValue.FromError(SheetError.Value);
        return SheetValue.FromBoolean(truths.All(run => run.Value.Number != 0));
    }
}
