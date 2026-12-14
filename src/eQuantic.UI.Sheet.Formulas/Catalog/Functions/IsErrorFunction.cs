using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>ISERROR</c>: whether a value is any error.</summary>
internal static class IsErrorFunction
{
    public static FormulaFunction Create() =>
        new("ISERROR", [new FormulaParameter("value")], Evaluate, FormulaCategory.Information);

    private static SheetValue Evaluate(FormulaArguments args)
    {
        return SheetValue.FromBoolean(args.Value(0).Kind == SheetValueKind.Error);
    }
}
