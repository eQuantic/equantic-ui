using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>AND</c>: true when every truth its arguments hold is true; <c>#VALUE!</c> when they hold none.</summary>
internal static class AndFunction
{
    public static FormulaFunction Create() =>
        new("AND", [new FormulaParameter("logical1"), new FormulaParameter("logical2", Optional: true, Repeating: true)], Evaluate, FormulaCategory.Logic);

    private static SheetValue Evaluate(FormulaArguments args)
    {
        var any = false;
        var all = true;
        for (var i = 0; i < args.Count; i++)
        {
            foreach (var truth in args.Booleans(i))
            {
                any = true;
                if (!truth) all = false;
            }
        }
        return any ? SheetValue.FromBoolean(all) : SheetValue.FromError(SheetError.Value);
    }
}
