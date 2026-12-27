using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>IFNA</c>: its first argument, or its second when the first is <c>#N/A</c>; any other error stays.</summary>
internal static class IfNaFunction
{
    public static FormulaFunction Create() =>
        new("IFNA", [new FormulaParameter("value"), new FormulaParameter("value_if_na")], Evaluate, FormulaCategory.Logic)
        {
            LocalName = () => FormulaNames.IFNA,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var value = args.Value(0);
        return value.Kind == SheetValueKind.Error && value.Error == SheetError.NotAvailable ? args.Value(1) : value;
    }
}
