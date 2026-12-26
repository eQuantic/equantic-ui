using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>IFS</c>: the value beside the first test that is true, <c>#N/A</c> when none is, and <c>#VALUE!</c> for a test
/// with no value beside it. A test after the true one is never read.</summary>
internal static class IfsFunction
{
    public static FormulaFunction Create() =>
        new("IFS", [new FormulaParameter("logical_test", Repeating: true), new FormulaParameter("value_if_true", Repeating: true)], Evaluate, FormulaCategory.Logic)
        {
            LocalName = () => FormulaNames.IFS,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        if (args.Count % 2 != 0) return SheetValue.FromError(SheetError.Value);
        for (var i = 0; i < args.Count; i += 2)
        {
            var passes = args.Boolean(i);
            // A test that could not be read is the answer, and the ones after it are never read.
            if (args.Error != SheetError.None) break;
            if (passes) return args.Argument(i + 1);
        }
        return SheetValue.FromError(SheetError.NotAvailable);
    }
}
