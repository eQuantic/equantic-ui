using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>LEN</c>: how many characters a text has, counted in UTF-16 code units as Excel counts them.</summary>
internal static class LenFunction
{
    public static FormulaFunction Create() =>
        new("LEN", [new FormulaParameter("text")], Evaluate, FormulaCategory.Text)
        {
            LocalName = () => FormulaNames.LEN,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        return SheetValue.FromNumber(args.Text(0).Length);
    }
}
