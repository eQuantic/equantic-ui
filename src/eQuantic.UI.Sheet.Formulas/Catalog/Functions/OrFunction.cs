using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>OR</c>: true when any truth its arguments hold is true; <c>#VALUE!</c> when they hold none.</summary>
internal static class OrFunction
{
    public static FormulaFunction Create() =>
        new("OR", [new FormulaParameter("logical1"), new FormulaParameter("logical2", Optional: true, Repeating: true)], Evaluate, FormulaCategory.Logic);

    private static SheetValue Evaluate(FormulaArguments args)
    {
        var any = false;
        var some = false;
        for (var i = 0; i < args.Count; i++)
        {
            foreach (var truth in args.Booleans(i))
            {
                any = true;
                if (truth) some = true;
            }
        }
        return any ? SheetValue.FromBoolean(some) : SheetValue.FromError(SheetError.Value);
    }
}
