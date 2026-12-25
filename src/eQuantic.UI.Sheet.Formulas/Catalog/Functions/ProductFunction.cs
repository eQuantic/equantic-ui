using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>PRODUCT</c>: the product of every number its arguments hold, 0 when they hold none.</summary>
internal static class ProductFunction
{
    public static FormulaFunction Create() =>
        new("PRODUCT", [new FormulaParameter("number1", Reading: FormulaReading.Values), new FormulaParameter("number2", Optional: true, Repeating: true, Reading: FormulaReading.Values)], Evaluate, FormulaCategory.Math)
        {
            LocalName = () => FormulaNames.PRODUCT,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var product = 1.0;
        var any = false;
        for (var i = 0; i < args.Count; i++)
        {
            args.EachNumber(i, (number, times) =>
            {
                product *= times == 1 ? number : Math.Pow(number, times);
                any = true;
            });
        }
        return SheetValue.FromNumber(any ? product : 0);
    }
}
