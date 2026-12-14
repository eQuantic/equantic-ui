using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>MIN</c>: the least number its arguments hold, 0 when they hold none.</summary>
internal static class MinFunction
{
    public static FormulaFunction Create() =>
        new("MIN", [new FormulaParameter("number1"), new FormulaParameter("number2", Optional: true, Repeating: true)], Evaluate, FormulaCategory.Statistics);

    private static SheetValue Evaluate(FormulaArguments args)
    {
        var found = false;
        var least = 0.0;
        for (var i = 0; i < args.Count; i++)
        {
            foreach (var number in args.Numbers(i))
            {
                if (!found || number < least) least = number;
                found = true;
            }
        }
        return SheetValue.FromNumber(least);
    }
}
