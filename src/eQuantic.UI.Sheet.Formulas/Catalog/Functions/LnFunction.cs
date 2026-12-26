using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>LN</c>: the natural logarithm of a number above 0; <c>#NUM!</c> otherwise.</summary>
internal static class LnFunction
{
    public static FormulaFunction Create() =>
        new("LN", [new FormulaParameter("number")], Evaluate, FormulaCategory.Math)
        {
            LocalName = () => FormulaNames.LN,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var number = args.Number(0);
        if (number <= 0) return SheetValue.FromError(SheetError.Number);
        return SheetValue.FromNumber(Math.Log(number));
    }
}
