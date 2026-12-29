using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>REPLACE</c>: a text with a count of characters from a place, the first being 1, replaced by another; a
/// place past the end appends it. A place before 1 or a negative count is <c>#VALUE!</c>.</summary>
internal static class ReplaceFunction
{
    public static FormulaFunction Create() =>
        new("REPLACE", [new FormulaParameter("old_text"), new FormulaParameter("start_num"), new FormulaParameter("num_chars"), new FormulaParameter("new_text")], Evaluate, FormulaCategory.Text)
        {
            LocalName = () => FormulaNames.REPLACE,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var text = args.Text(0);
        var start = args.Integer(1);
        var count = args.Integer(2);
        var replacement = args.Text(3);
        if (start < 1 || count < 0) return SheetValue.FromError(SheetError.Value);
        var from = Math.Min(start - 1, text.Length);
        var taken = Math.Min(count, text.Length - from);
        return FormulaCoercion.Held(text.Substring(0, from) + replacement + text.Substring(from + taken));
    }
}
