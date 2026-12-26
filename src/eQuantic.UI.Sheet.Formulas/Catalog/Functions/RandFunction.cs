using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>RAND</c>: a number from 0 up to and without 1, from the calculator's source, a new one in each step.</summary>
internal static class RandFunction
{
    public static FormulaFunction Create() =>
        new("RAND", [], Evaluate, FormulaCategory.Math, Volatile: true)
        {
            LocalName = () => FormulaNames.RAND,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        return SheetValue.FromNumber(args.NextRandom());
    }
}
