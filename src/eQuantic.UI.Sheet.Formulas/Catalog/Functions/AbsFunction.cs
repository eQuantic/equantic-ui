using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>ABS</c>: a number without its sign.</summary>
internal static class AbsFunction
{
    public static FormulaFunction Create() =>
        new("ABS", [new FormulaParameter("number")], Evaluate, FormulaCategory.Math)
        {
            LocalName = () => FormulaNames.ABS,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        return SheetValue.FromNumber(Math.Abs(args.Number(0)));
    }
}
