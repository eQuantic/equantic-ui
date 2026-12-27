using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>SQRT</c>: the square root of a number; <c>#NUM!</c> for a negative one.</summary>
internal static class SqrtFunction
{
    public static FormulaFunction Create() =>
        new("SQRT", [new FormulaParameter("number")], Evaluate, FormulaCategory.Math)
        {
            LocalName = () => FormulaNames.SQRT,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var number = args.Number(0);
        return number < 0 ? SheetValue.FromError(SheetError.Number) : SheetValue.FromNumber(Math.Sqrt(number));
    }
}
