using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>INT</c>: the whole number a number is rounded down to, toward minus infinity: <c>INT(-2.5)</c> is -3. The number is
/// taken as its fifteen significant digits show it (<see cref="FormulaDecimal"/>): <c>INT(0.29*100)</c> is 29.</summary>
internal static class IntFunction
{
    public static FormulaFunction Create() =>
        new("INT", [new FormulaParameter("number")], Evaluate, FormulaCategory.Math)
        {
            LocalName = () => FormulaNames.INT,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        return SheetValue.FromNumber(new FormulaDecimal(args.Number(0)).Floor());
    }
}
