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
        if (args.Count < 2) return number <= 0 ? SheetValue.FromError(SheetError.Number) : SheetValue.FromNumber(Math.Log10(number));
        // A base that is written divides two natural logarithms, 10 too: LOG(1000) is 3 and LOG(1000,10) is
        // 2.9999999999999996, as Excel keeps them.
        var radix = args.Number(1);
        if (number <= 0 || radix <= 0) return SheetValue.FromError(SheetError.Number);
        if (radix == 1) return SheetValue.FromError(SheetError.DivideByZero);
        return SheetValue.FromNumber(Math.Log(number) / Math.Log(radix));
    }
}
