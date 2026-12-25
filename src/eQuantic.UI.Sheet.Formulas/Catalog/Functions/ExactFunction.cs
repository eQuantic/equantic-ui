using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>EXACT</c>: whether two texts are the same, character for character, a number as General writes it.</summary>
internal static class ExactFunction
{
    public static FormulaFunction Create() =>
        new("EXACT", [new FormulaParameter("text1"), new FormulaParameter("text2")], Evaluate, FormulaCategory.Text)
        {
            LocalName = () => FormulaNames.EXACT,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        return SheetValue.FromBoolean(string.Equals(args.Text(0), args.Text(1), StringComparison.Ordinal));
    }
}
