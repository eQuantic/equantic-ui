using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>MID</c>: a count of characters of a text from a place, the first being 1. A place before 1, a negative count or a number too large to hold (<see cref="FormulaArguments.Integer"/>) is <c>#VALUE!</c>; a place past the end is an empty text.</summary>
internal static class MidFunction
{
    public static FormulaFunction Create() =>
        new("MID", [new FormulaParameter("text"), new FormulaParameter("start_num"), new FormulaParameter("num_chars")], Evaluate, FormulaCategory.Text)
        {
            LocalName = () => FormulaNames.MID,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var text = args.Text(0);
        var start = args.Integer(1);
        var count = args.Integer(2);
        if (start < 1 || count < 0) return SheetValue.FromError(SheetError.Value);
        var from = start - 1;
        if (from >= text.Length) return SheetValue.FromText("");
        var length = Math.Min(count, text.Length - from);
        return SheetValue.FromText(text.Substring(from, length));
    }
}
