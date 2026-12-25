using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>RIGHT</c>: the last characters of a text, one when the count is left out; a negative count, or one too large to hold (<see cref="FormulaArguments.Integer"/>), is <c>#VALUE!</c>.</summary>
internal static class RightFunction
{
    public static FormulaFunction Create() =>
        new("RIGHT", [new FormulaParameter("text"), new FormulaParameter("num_chars", Optional: true)], Evaluate, FormulaCategory.Text)
        {
            LocalName = () => FormulaNames.RIGHT,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var text = args.Text(0);
        var count = args.Count > 1 ? args.Integer(1) : 1;
        if (count < 0) return SheetValue.FromError(SheetError.Value);
        var length = Math.Min(count, text.Length);
        return SheetValue.FromText(text.Substring(text.Length - length));
    }
}
