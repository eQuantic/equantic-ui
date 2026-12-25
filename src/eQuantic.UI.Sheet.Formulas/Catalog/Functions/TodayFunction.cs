using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>TODAY</c>: the date of the sheet's clock, read once a step.</summary>
internal static class TodayFunction
{
    public static FormulaFunction Create() =>
        new("TODAY", [], Evaluate, FormulaCategory.Date, Volatile: true)
        {
            LocalName = () => FormulaNames.TODAY,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        return SheetValue.FromDate(args.Now.Date);
    }
}
