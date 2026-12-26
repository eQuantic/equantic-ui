using System.Text;
using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>CONCAT</c>: the texts of its arguments joined, a range's cells in turn. <c>#VALUE!</c> past what a cell
/// holds.</summary>
internal static class ConcatFunction
{
    public static FormulaFunction Create() =>
        new("CONCAT", [new FormulaParameter("text1", Reading: FormulaReading.Values), new FormulaParameter("text2", Optional: true, Repeating: true, Reading: FormulaReading.Values)], Evaluate, FormulaCategory.Text)
        {
            LocalName = () => FormulaNames.CONCAT,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var joined = new StringBuilder();
        for (var i = 0; i < args.Count; i++)
        {
            foreach (var text in args.Texts(i))
            {
                joined.Append(text);
                if (joined.Length > FormulaCoercion.TextLimit) return SheetValue.FromError(SheetError.Value);
            }
        }
        return SheetValue.FromText(joined.ToString());
    }
}
