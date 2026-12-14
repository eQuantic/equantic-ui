using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>ABS</c>: a number without its sign.</summary>
internal static class AbsFunction
{
    public static FormulaFunction Create() =>
        new("ABS", [new FormulaParameter("number")], Evaluate, FormulaCategory.Math);

    private static SheetValue Evaluate(FormulaArguments args)
    {
        return SheetValue.FromNumber(Math.Abs(args.Number(0)));
    }
}
