using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>POWER</c>: a number raised to a power, which is what the operator <c>^</c> is, and the one place the two rules are written: <c>0^0</c> is <c>#NUM!</c> and a zero raised to a negative power is <c>#DIV/0!</c>.</summary>
internal static class PowerFunction
{
    public static FormulaFunction Create() =>
        new("POWER", [new FormulaParameter("number"), new FormulaParameter("power")], Evaluate, FormulaCategory.Math);

    /// <summary>The power of <paramref name="number"/> raised to <paramref name="power"/>, which the operator <c>^</c> answers too.
    /// A result that is no finite number is left for the caller to turn into <c>#NUM!</c>.</summary>
    public static SheetValue Of(double number, double power)
    {
        if (number == 0 && power == 0) return SheetValue.FromError(SheetError.Number);
        if (number == 0 && power < 0) return SheetValue.FromError(SheetError.DivideByZero);
        return SheetValue.FromNumber(Math.Pow(number, power));
    }

    private static SheetValue Evaluate(FormulaArguments args)
    {
        return Of(args.Number(0), args.Number(1));
    }
}
