using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>RANDBETWEEN</c>: a whole number between two, both included, the bottom rounded up and the top down;
/// <c>#NUM!</c> when nothing lies between them.</summary>
internal static class RandBetweenFunction
{
    public static FormulaFunction Create() =>
        new("RANDBETWEEN", [new FormulaParameter("bottom"), new FormulaParameter("top")], Evaluate, FormulaCategory.Math, Volatile: true)
        {
            LocalName = () => FormulaNames.RANDBETWEEN,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var bottom = Math.Ceiling(args.Number(0));
        var top = Math.Floor(args.Number(1));
        if (bottom > top) return SheetValue.FromError(SheetError.Number);
        return SheetValue.FromNumber(bottom + Math.Floor(args.NextRandom() * (top - bottom + 1)));
    }
}
