using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>PRODUCT</c>: the product of every number its arguments hold, 0 when they hold none.</summary>
internal static class ProductFunction
{
    public static FormulaFunction Create() =>
        new("PRODUCT", [new FormulaParameter("number1"), new FormulaParameter("number2", Optional: true, Repeating: true)], Evaluate, FormulaCategory.Math);

    private static SheetValue Evaluate(FormulaArguments args)
    {
        var product = 1.0;
        var any = false;
        for (var i = 0; i < args.Count; i++)
        {
            foreach (var number in args.Numbers(i))
            {
                product *= number;
                any = true;
            }
        }
        return SheetValue.FromNumber(any ? product : 0);
    }
}
