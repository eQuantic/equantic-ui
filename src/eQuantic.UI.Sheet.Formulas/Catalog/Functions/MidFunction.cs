using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>MID</c>: a count of characters of a text from a place, the first being 1. A place before 1 or a negative count is <c>#VALUE!</c>; a place past the end is an empty text.</summary>
internal static class MidFunction
{
    public static FormulaFunction Create() =>
        new("MID", [new FormulaParameter("text"), new FormulaParameter("start_num"), new FormulaParameter("num_chars")], Evaluate, FormulaCategory.Text);

    private static SheetValue Evaluate(FormulaArguments args)
    {
        var text = args.Text(0);
        var start = args.Number(1);
        var count = args.Number(2);
        if (start < 1 || count < 0) return SheetValue.FromError(SheetError.Value);
        var place = Math.Floor(start) - 1;
        if (place >= text.Length) return SheetValue.FromText("");
        var from = (int)place;
        var length = (int)Math.Min(Math.Floor(count), text.Length - from);
        return SheetValue.FromText(text.Substring(from, length));
    }
}
