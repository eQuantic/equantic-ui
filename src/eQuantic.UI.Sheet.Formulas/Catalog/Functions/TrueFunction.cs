using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>TRUE</c>: the boolean true.</summary>
internal static class TrueFunction
{
    public static FormulaFunction Create() =>
        new("TRUE", [], Evaluate, FormulaCategory.Logic);

    private static SheetValue Evaluate(FormulaArguments args)
    {
        return SheetValue.FromBoolean(true);
    }
}
