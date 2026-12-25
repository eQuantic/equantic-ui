using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>NA</c>: the error <c>#N/A</c>, which says a value is not available.</summary>
internal static class NaFunction
{
    public static FormulaFunction Create() =>
        new("NA", [], Evaluate, FormulaCategory.Information)
        {
            LocalName = () => FormulaNames.NA,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        return SheetValue.FromError(SheetError.NotAvailable);
    }
}
