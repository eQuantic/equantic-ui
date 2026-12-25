using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>TRUNC</c>: a number cut at a count of places (none when left out), toward zero: <c>TRUNC(-2.5)</c> is -2. The number is
/// taken as its fifteen significant digits show it (<see cref="FormulaDecimal"/>): <c>TRUNC(0.29*100)</c> is 29.</summary>
internal static class TruncFunction
{
    public static FormulaFunction Create() =>
        new("TRUNC", [new FormulaParameter("number"), new FormulaParameter("num_digits", Optional: true)], Evaluate, FormulaCategory.Math)
        {
            LocalName = () => FormulaNames.TRUNC,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var number = new FormulaDecimal(args.Number(0));
        return SheetValue.FromNumber(number.RoundDown(args.Count < 2 ? 0 : args.Number(1)));
    }
}
