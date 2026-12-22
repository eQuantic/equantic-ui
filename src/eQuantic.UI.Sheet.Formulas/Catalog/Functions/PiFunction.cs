using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>PI</c>: the number pi.</summary>
internal static class PiFunction
{
    public static FormulaFunction Create() =>
        new("PI", [], Evaluate, FormulaCategory.Math);

    private static SheetValue Evaluate(FormulaArguments args)
    {
        return SheetValue.FromNumber(Math.PI);
    }
}
