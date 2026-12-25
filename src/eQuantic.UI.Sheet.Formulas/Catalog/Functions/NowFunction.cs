using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>NOW</c>: the date and the time of the sheet's clock, read once a step.</summary>
internal static class NowFunction
{
    public static FormulaFunction Create() =>
        new("NOW", [], Evaluate, FormulaCategory.Date, Volatile: true)
        {
            LocalName = () => FormulaNames.NOW,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        return SheetValue.FromDate(args.Now);
    }
}
