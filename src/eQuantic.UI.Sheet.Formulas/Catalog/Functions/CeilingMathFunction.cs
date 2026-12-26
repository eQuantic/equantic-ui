using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>CEILING.MATH</c>: a number rounded up to a multiple of the significance, 1 when left out, whose sign is
/// ignored; a mode that is not 0 rounds a negative number away from zero instead.</summary>
internal static class CeilingMathFunction
{
    public static FormulaFunction Create() =>
        new("CEILING.MATH", [new FormulaParameter("number"), new FormulaParameter("significance", Optional: true), new FormulaParameter("mode", Optional: true)], Evaluate, FormulaCategory.Math)
        {
            LocalName = () => FormulaNames.CEILING_MATH,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        return Multiple(args, up: true);
    }

    /// <summary>The multiple of the significance <c>CEILING.MATH</c> and <c>FLOOR.MATH</c> round to, up or down, a mode
    /// that is not 0 turning a negative number's direction around. The count of multiples is taken as its fifteen digits
    /// show it, so <c>0.3</c> is three times <c>0.1</c>.</summary>
    internal static FormulaOperand Multiple(FormulaArguments args, bool up)
    {
        var number = args.Number(0);
        var significance = args.IsMissing(1) ? 1 : Math.Abs(args.Number(1));
        var mode = args.IsMissing(2) ? 0 : args.Number(2);
        if (number == 0 || significance == 0) return SheetValue.FromNumber(0);
        var rises = number < 0 && mode != 0 ? !up : up;
        var count = number / significance;
        var whole = rises ? -new FormulaDecimal(-count).Floor() : new FormulaDecimal(count).Floor();
        return SheetValue.FromNumber(whole * significance);
    }
}
