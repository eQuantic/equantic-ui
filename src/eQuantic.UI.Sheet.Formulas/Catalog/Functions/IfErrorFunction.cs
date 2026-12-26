using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>IFERROR</c>: its first argument, or its second when the first is an error. It reads the error as a value, so it is no result.</summary>
internal static class IfErrorFunction
{
    public static FormulaFunction Create() =>
        new("IFERROR", [new FormulaParameter("value"), new FormulaParameter("value_if_error")], Evaluate, FormulaCategory.Logic)
        {
            LocalName = () => FormulaNames.IFERROR,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var value = args.Value(0);
        return value.Kind == SheetValueKind.Error ? args.Value(1) : value;
    }
}
