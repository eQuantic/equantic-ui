using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>INT</c>: the whole number a number is rounded down to, toward minus infinity: <c>INT(-2.5)</c> is -3.</summary>
internal static class IntFunction
{
    public static FormulaFunction Create() =>
        new("INT", [new FormulaParameter("number")], Evaluate, FormulaCategory.Math);

    private static SheetValue Evaluate(FormulaArguments args)
    {
        return SheetValue.FromNumber(Math.Floor(args.Number(0)));
    }
}
