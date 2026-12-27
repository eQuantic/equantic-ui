using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>UPPER</c>: a text in capitals, by the current culture's casing, as <see cref="LowerFunction"/> is in small letters: in Turkish <c>i</c> is <c>İ</c>.</summary>
internal static class UpperFunction
{
    public static FormulaFunction Create() =>
        new("UPPER", [new FormulaParameter("text")], Evaluate, FormulaCategory.Text)
        {
            LocalName = () => FormulaNames.UPPER,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        return SheetValue.FromText(args.Text(0).ToUpper());
    }
}
