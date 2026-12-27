using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>FLOOR.MATH</c>: a number rounded down to a multiple of the significance, 1 when left out, whose sign is
/// ignored; a mode that is not 0 rounds a negative number toward zero instead.</summary>
internal static class FloorMathFunction
{
    public static FormulaFunction Create() =>
        new("FLOOR.MATH", [new FormulaParameter("number"), new FormulaParameter("significance", Optional: true), new FormulaParameter("mode", Optional: true)], Evaluate, FormulaCategory.Math)
        {
            LocalName = () => FormulaNames.FLOOR_MATH,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        return CeilingMathFunction.Multiple(args, up: false);
    }
}
