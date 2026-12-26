using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>SIGN</c>: 1 for a positive number, -1 for a negative one and 0 for zero.</summary>
internal static class SignFunction
{
    public static FormulaFunction Create() =>
        new("SIGN", [new FormulaParameter("number")], Evaluate, FormulaCategory.Math)
        {
            LocalName = () => FormulaNames.SIGN,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        return SheetValue.FromNumber(Math.Sign(args.Number(0)));
    }
}
