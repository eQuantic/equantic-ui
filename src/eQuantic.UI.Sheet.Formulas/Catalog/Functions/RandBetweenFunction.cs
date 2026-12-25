using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>RANDBETWEEN</c>: a whole number between two, both included, the bottom rounded up and the top down;
/// <c>#NUM!</c> when the bottom is above the top as they are written, and the bottom rounded up when no whole number lies
/// between them.</summary>
internal static class RandBetweenFunction
{
    public static FormulaFunction Create() =>
        new("RANDBETWEEN", [new FormulaParameter("bottom"), new FormulaParameter("top")], Evaluate, FormulaCategory.Math, Volatile: true)
        {
            LocalName = () => FormulaNames.RANDBETWEEN,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var least = args.StrictNumber(0);
        var most = args.StrictNumber(1);
        if (least > most) return SheetValue.FromError(SheetError.Number);
        var bottom = Math.Ceiling(least);
        // How many whole numbers there are to choose from, none between 1.2 and 1.8, where the bottom is the answer.
        var numbers = Math.Floor(most) - bottom + 1;
        return SheetValue.FromNumber(bottom + Math.Floor(args.NextRandom() * numbers));
    }
}
