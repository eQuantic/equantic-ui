using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>FIND</c>: where a text starts within another, from a place, the first being 1, telling capitals and accents
/// apart; <c>#VALUE!</c> when it is not there, or the place is below 1 or past the text's end. An empty text is found at
/// the place.</summary>
internal static class FindFunction
{
    public static FormulaFunction Create() =>
        new("FIND", [new FormulaParameter("find_text"), new FormulaParameter("within_text"), new FormulaParameter("start_num", Optional: true)], Evaluate, FormulaCategory.Text)
        {
            LocalName = () => FormulaNames.FIND,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        return Position(args, (find, within, from) => within.IndexOf(find, from, StringComparison.Ordinal));
    }

    /// <summary>The place <c>FIND</c> and <c>SEARCH</c> answer, the first being 1, where <paramref name="place"/> says a
    /// text stands within another from a place counted from 0; <c>#VALUE!</c> where it says -1, and for a start below 1 or
    /// past the text's end.</summary>
    internal static FormulaOperand Position(FormulaArguments args, Func<string, string, int, int> place)
    {
        var find = args.Text(0);
        var within = args.Text(1);
        var start = args.Count > 2 ? args.Integer(2) : 1;
        if (start < 1 || start > within.Length + 1) return SheetValue.FromError(SheetError.Value);
        var at = place(find, within, start - 1);
        if (at < 0) return SheetValue.FromError(SheetError.Value);
        return SheetValue.FromNumber(at + 1);
    }
}
