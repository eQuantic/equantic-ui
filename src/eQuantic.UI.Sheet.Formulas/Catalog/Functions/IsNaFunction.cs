using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>ISNA</c>: whether a value is <c>#N/A</c>.</summary>
internal static class IsNaFunction
{
    public static FormulaFunction Create() =>
        new("ISNA", [new FormulaParameter("value")], Evaluate, FormulaCategory.Information)
        {
            LocalName = () => FormulaNames.ISNA,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var value = args.Value(0);
        return SheetValue.FromBoolean(value.Kind == SheetValueKind.Error && value.Error == SheetError.NotAvailable);
    }
}
