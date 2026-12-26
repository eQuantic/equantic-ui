using System.Text;
using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>PROPER</c>: a text with the first letter of each run of letters capital and the rest small: a letter after
/// anything that is no letter, a digit or an apostrophe included, starts a run. The whole text is made small first and then
/// capital, so a dotted capital <c>İ</c> and a dotless <c>ı</c> that start a run are a plain <c>I</c>, as Excel answers
/// them.</summary>
internal static class ProperFunction
{
    public static FormulaFunction Create() =>
        new("PROPER", [new FormulaParameter("text")], Evaluate, FormulaCategory.Text)
        {
            LocalName = () => FormulaNames.PROPER,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var small = args.Text(0).ToLower();
        // One character is one capital, so a place in one text is the same place in the other.
        var capital = small.ToUpper();
        var proper = new StringBuilder();
        var afterLetter = false;
        for (var i = 0; i < small.Length; i++)
        {
            proper.Append(afterLetter ? small[i] : capital[i]);
            afterLetter = char.IsLetter(small[i]);
        }
        return SheetValue.FromText(proper.ToString());
    }
}
