using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>FALSE</c>: the boolean false.</summary>
internal static class FalseFunction
{
    public static FormulaFunction Create() =>
        new("FALSE", [], Evaluate, FormulaCategory.Logic)
        {
            LocalName = () => FormulaNames.FALSE,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        return SheetValue.FromBoolean(false);
    }
}
