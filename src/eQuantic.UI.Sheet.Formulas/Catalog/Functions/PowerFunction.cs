using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>POWER</c>: a number raised to a power, which is what the operator <c>^</c> is, and the one place the two rules are written: <c>0^0</c> is <c>#NUM!</c>, a zero raised to a negative power is <c>#DIV/0!</c>,
/// and a negative number raised to the reciprocal of an odd whole number is that odd root, negative: <c>(-8)^(1/3)</c> is -1.9999999999999998, as Excel computes it, while any other fractional power of a negative number is <c>#NUM!</c>.</summary>
internal static class PowerFunction
{
    public static FormulaFunction Create() =>
        new("POWER", [new FormulaParameter("number"), new FormulaParameter("power")], Evaluate, FormulaCategory.Math)
        {
            LocalName = () => FormulaNames.POWER,
        };

    /// <summary>The power of <paramref name="number"/> raised to <paramref name="power"/>, which the operator <c>^</c> answers too.
    /// A result that is no finite number is left for the caller to turn into <c>#NUM!</c>.</summary>
    public static SheetValue Of(double number, double power)
    {
        if (number == 0 && power == 0) return SheetValue.FromError(SheetError.Number);
        if (number == 0 && power < 0) return SheetValue.FromError(SheetError.DivideByZero);
        if (number < 0 && IsOddRoot(power)) return SheetValue.FromNumber(-Math.Exp(Math.Log(-number) * power));
        return SheetValue.FromNumber(Math.Pow(number, power));
    }

    /// <summary>Whether <paramref name="power"/> is the reciprocal of an odd whole number, as <c>1/3</c> is: the root of a negative
    /// number there is real. The reciprocal is matched to the fifteen digits Excel keeps, as <c>1/49</c> is not exactly the power
    /// of 49 it is written for.</summary>
    private static bool IsOddRoot(double power)
    {
        if (power == 0 || double.IsNaN(power) || double.IsInfinity(power)) return false;
        var root = Math.Round(1 / power);
        if (Math.Abs(root) >= 1e15 || Math.Abs(root % 2) != 1) return false;
        return Math.Abs(power - 1 / root) <= Math.Abs(power) * 1e-14;
    }

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        return Of(args.Number(0), args.Number(1));
    }
}
