using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>ROUNDUP</c>: a number rounded to a count of places, away from zero.</summary>
internal static class RoundUpFunction
{
    public static FormulaFunction Create() =>
        new("ROUNDUP", [new FormulaParameter("number"), new FormulaParameter("num_digits")], Evaluate, FormulaCategory.Math)
        {
            LocalName = () => FormulaNames.ROUNDUP,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        return SheetValue.FromNumber(new FormulaDecimal(args.Number(0)).RoundUp(args.Number(1)));
    }
}
