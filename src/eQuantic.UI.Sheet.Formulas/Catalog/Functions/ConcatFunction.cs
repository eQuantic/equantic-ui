using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>CONCAT</c>: the texts of its arguments joined, a range's cells in turn.</summary>
internal static class ConcatFunction
{
    public static FormulaFunction Create() =>
        new("CONCAT", [new FormulaParameter("text1"), new FormulaParameter("text2", Optional: true, Repeating: true)], Evaluate, FormulaCategory.Text);

    private static SheetValue Evaluate(FormulaArguments args)
    {
        var joined = "";
        for (var i = 0; i < args.Count; i++)
            foreach (var text in args.Texts(i)) joined += text;
        return SheetValue.FromText(joined);
    }
}
