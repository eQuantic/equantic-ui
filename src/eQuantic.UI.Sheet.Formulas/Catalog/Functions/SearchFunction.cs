using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>SEARCH</c>: where a text starts within another, as <c>FIND</c> answers it, but telling no capitals apart
/// and reading <c>*</c>, <c>?</c> and <c>~</c> as Excel's wildcards (<see cref="FormulaPattern"/>).</summary>
internal static class SearchFunction
{
    public static FormulaFunction Create() =>
        new("SEARCH", [new FormulaParameter("find_text"), new FormulaParameter("within_text"), new FormulaParameter("start_num", Optional: true)], Evaluate, FormulaCategory.Text)
        {
            LocalName = () => FormulaNames.SEARCH,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        // Where FIND finds nothing at the very end of a text, SEARCH finds no place there.
        return FindFunction.Position(args, (find, within, from) => from < within.Length ? new FormulaPattern(find).IndexIn(within, from) : -1);
    }
}
