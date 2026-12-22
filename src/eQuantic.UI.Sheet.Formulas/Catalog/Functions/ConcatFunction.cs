using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>CONCAT</c>: the texts of its arguments joined, a range's cells in turn.</summary>
internal static class ConcatFunction
{
    public static FormulaFunction Create() =>
        new("CONCAT", [new FormulaParameter("text1", Reading: FormulaReading.Values), new FormulaParameter("text2", Optional: true, Repeating: true, Reading: FormulaReading.Values)], Evaluate, FormulaCategory.Text)
        {
            LocalName = () => FormulaNames.CONCAT,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var joined = "";
        for (var i = 0; i < args.Count; i++)
            foreach (var text in args.Texts(i)) joined += text;
        return SheetValue.FromText(joined);
    }
}
