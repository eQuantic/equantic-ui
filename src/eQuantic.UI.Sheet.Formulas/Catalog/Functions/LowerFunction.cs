using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>LOWER</c>: a text in small letters, by the current culture's casing, as Excel's is: the dotted capital <c>İ</c> is <c>i</c>, which the invariant casing leaves as it is.</summary>
internal static class LowerFunction
{
    public static FormulaFunction Create() =>
        new("LOWER", [new FormulaParameter("text")], Evaluate, FormulaCategory.Text)
        {
            LocalName = () => FormulaNames.LOWER,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        return SheetValue.FromText(args.Text(0).ToLower());
    }
}
