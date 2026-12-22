using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>LOG</c>: the logarithm of a number in a base, 10 when left out: <c>#NUM!</c> for a number or a base of 0 or
/// less, <c>#DIV/0!</c> for a base of 1.</summary>
internal static class LogFunction
{
    public static FormulaFunction Create() =>
        new("LOG", [new FormulaParameter("number"), new FormulaParameter("base", Optional: true)], Evaluate, FormulaCategory.Math)
        {
            LocalName = () => FormulaNames.LOG,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var number = args.Number(0);
        var radix = args.Count > 1 ? args.Number(1) : 10;
        if (number <= 0 || radix <= 0) return SheetValue.FromError(SheetError.Number);
        if (radix == 1) return SheetValue.FromError(SheetError.DivideByZero);
        // Log10 is exact on the powers of ten, which the quotient of two natural logarithms is not.
        return SheetValue.FromNumber(radix == 10 ? Math.Log10(number) : Math.Log(number) / Math.Log(radix));
    }
}
