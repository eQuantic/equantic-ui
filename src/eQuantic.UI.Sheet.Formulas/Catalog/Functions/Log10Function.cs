using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>LOG10</c>: the logarithm in base 10 of a number above 0; <c>#NUM!</c> otherwise.</summary>
internal static class Log10Function
{
    public static FormulaFunction Create() =>
        new("LOG10", [new FormulaParameter("number")], Evaluate, FormulaCategory.Math)
        {
            LocalName = () => FormulaNames.LOG10,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var number = args.Number(0);
        if (number <= 0) return SheetValue.FromError(SheetError.Number);
        return SheetValue.FromNumber(Math.Log10(number));
    }
}
