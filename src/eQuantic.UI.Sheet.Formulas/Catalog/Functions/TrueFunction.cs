using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>TRUE</c>: the boolean true.</summary>
internal static class TrueFunction
{
    public static FormulaFunction Create() =>
        new("TRUE", [], Evaluate, FormulaCategory.Logic)
        {
            LocalName = () => FormulaNames.TRUE,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        return SheetValue.FromBoolean(true);
    }
}
