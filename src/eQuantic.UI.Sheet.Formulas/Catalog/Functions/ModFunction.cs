using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>MOD</c>: what is left of a number divided by another, with the divisor's sign: <c>MOD(-3,2)</c> is 1, where C#'s <c>%</c> gives -1. A divisor of 0 is <c>#DIV/0!</c>, and a number that
/// holds its divisor <see cref="QuotientLimit"/> times or more is <c>#NUM!</c>, as Excel answers.</summary>
internal static class ModFunction
{
    /// <summary>The quotient from which Excel answers <c>#NUM!</c>, on either side of zero: 1125899999999 divided by 1 leaves 0, and
    /// 1125900000000 leaves none (measured in Excel for the web, #2776).</summary>
    private const double QuotientLimit = 1_125_900_000_000;

    public static FormulaFunction Create() =>
        new("MOD", [new FormulaParameter("number"), new FormulaParameter("divisor")], Evaluate, FormulaCategory.Math)
        {
            LocalName = () => FormulaNames.MOD,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var number = args.Number(0);
        var divisor = args.Number(1);
        if (divisor == 0) return SheetValue.FromError(SheetError.DivideByZero);
        var quotient = number / divisor;
        if (Math.Abs(quotient) >= QuotientLimit) return SheetValue.FromError(SheetError.Number);
        return SheetValue.FromNumber(number - divisor * Math.Floor(quotient));
    }
}
