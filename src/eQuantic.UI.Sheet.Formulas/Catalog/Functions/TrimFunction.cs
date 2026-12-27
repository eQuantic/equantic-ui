using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>TRIM</c>: a text without the spaces at its ends and with each run of spaces inside it made one; only the space, as Excel does.</summary>
internal static class TrimFunction
{
    public static FormulaFunction Create() =>
        new("TRIM", [new FormulaParameter("text")], Evaluate, FormulaCategory.Text)
        {
            LocalName = () => FormulaNames.TRIM,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var words = new List<string>();
        foreach (var word in args.Text(0).Split(' '))
            if (word.Length > 0) words.Add(word);
        return SheetValue.FromText(string.Join(" ", words));
    }
}
