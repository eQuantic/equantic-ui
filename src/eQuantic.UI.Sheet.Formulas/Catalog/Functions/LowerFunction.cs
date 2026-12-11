using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>LOWER</c>: a text in small letters, by the invariant casing.</summary>
internal static class LowerFunction
{
    public static FormulaFunction Create() =>
        new("LOWER", [new FormulaParameter("text")], Evaluate, FormulaCategory.Text);

    private static SheetValue Evaluate(FormulaArguments args)
    {
        return SheetValue.FromText(args.Text(0).ToLowerInvariant());
    }
}
