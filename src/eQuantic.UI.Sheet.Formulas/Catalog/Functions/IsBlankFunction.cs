using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>ISBLANK</c>: whether a cell holds nothing; an empty text is something.</summary>
internal static class IsBlankFunction
{
    public static FormulaFunction Create() =>
        new("ISBLANK", [new FormulaParameter("value")], Evaluate, FormulaCategory.Information);

    private static SheetValue Evaluate(FormulaArguments args)
    {
        return SheetValue.FromBoolean(args.Value(0).Kind == SheetValueKind.Empty);
    }
}
