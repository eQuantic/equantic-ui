using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>MAX</c>: the greatest number its arguments hold, 0 when they hold none.</summary>
internal static class MaxFunction
{
    public static FormulaFunction Create() =>
        new("MAX", [new FormulaParameter("number1"), new FormulaParameter("number2", Optional: true, Repeating: true)], Evaluate, FormulaCategory.Statistics);

    private static SheetValue Evaluate(FormulaArguments args)
    {
        var found = false;
        var greatest = 0.0;
        for (var i = 0; i < args.Count; i++)
        {
            foreach (var number in args.Numbers(i))
            {
                if (!found || number > greatest) greatest = number;
                found = true;
            }
        }
        return SheetValue.FromNumber(greatest);
    }
}
