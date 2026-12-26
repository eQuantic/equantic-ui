using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>ISNUMBER</c>: whether a value is a number or a date.</summary>
internal static class IsNumberFunction
{
    public static FormulaFunction Create() =>
        new("ISNUMBER", [new FormulaParameter("value")], Evaluate, FormulaCategory.Information)
        {
            LocalName = () => FormulaNames.ISNUMBER,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        return SheetValue.FromBoolean(args.Value(0).IsNumeric);
    }
}
