using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>PROPER</c>: a text with the first letter of each run of letters capital and the rest small: a letter after
/// anything that is no letter, a digit or an apostrophe included, starts a run.</summary>
internal static class ProperFunction
{
    public static FormulaFunction Create() =>
        new("PROPER", [new FormulaParameter("text")], Evaluate, FormulaCategory.Text)
        {
            LocalName = () => FormulaNames.PROPER,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var text = args.Text(0);
        var proper = "";
        var afterLetter = false;
        foreach (var c in text)
        {
            proper += afterLetter ? char.ToLowerInvariant(c) : char.ToUpperInvariant(c);
            afterLetter = char.IsLetter(c);
        }
        return SheetValue.FromText(proper);
    }
}
