using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>ROUND</c>: a number rounded to a count of places, a half going away from zero, as Excel rounds the fifteen digits it shows (<see cref="FormulaDecimal"/>): <c>ROUND(2.675,2)</c> is 2.68.</summary>
internal static class RoundFunction
{
    public static FormulaFunction Create() =>
        new("ROUND", [new FormulaParameter("number"), new FormulaParameter("num_digits")], Evaluate, FormulaCategory.Math)
        {
            LocalName = () => FormulaNames.ROUND,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        return SheetValue.FromNumber(new FormulaDecimal(args.Number(0)).Round(args.Number(1)));
    }
}
