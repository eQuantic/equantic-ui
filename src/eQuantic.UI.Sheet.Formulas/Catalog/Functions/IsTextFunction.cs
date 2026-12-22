using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>ISTEXT</c>: whether a value is a text.</summary>
internal static class IsTextFunction
{
    public static FormulaFunction Create() =>
        new("ISTEXT", [new FormulaParameter("value")], Evaluate, FormulaCategory.Information);

    private static SheetValue Evaluate(FormulaArguments args)
    {
        return SheetValue.FromBoolean(args.Value(0).Kind == SheetValueKind.Text);
    }
}
