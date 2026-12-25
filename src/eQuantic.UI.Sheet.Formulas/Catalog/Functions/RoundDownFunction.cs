using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>ROUNDDOWN</c>: a number rounded to a count of places, toward zero.</summary>
internal static class RoundDownFunction
{
    public static FormulaFunction Create() =>
        new("ROUNDDOWN", [new FormulaParameter("number"), new FormulaParameter("num_digits")], Evaluate, FormulaCategory.Math)
        {
            LocalName = () => FormulaNames.ROUNDDOWN,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        return SheetValue.FromNumber(new FormulaDecimal(args.Number(0)).RoundDown(args.Number(1)));
    }
}
