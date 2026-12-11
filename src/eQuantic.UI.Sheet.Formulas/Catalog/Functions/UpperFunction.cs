using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>UPPER</c>: a text in capitals, by the invariant casing.</summary>
internal static class UpperFunction
{
    public static FormulaFunction Create() =>
        new("UPPER", [new FormulaParameter("text")], Evaluate, FormulaCategory.Text);

    private static SheetValue Evaluate(FormulaArguments args)
    {
        return SheetValue.FromText(args.Text(0).ToUpperInvariant());
    }
}
