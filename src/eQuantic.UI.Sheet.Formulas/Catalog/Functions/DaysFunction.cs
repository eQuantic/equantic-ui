using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>DAYS</c>: the days from the second date to the first, the times of day left out.</summary>
internal static class DaysFunction
{
    public static FormulaFunction Create() =>
        new("DAYS", [new FormulaParameter("end_date"), new FormulaParameter("start_date")], Evaluate, FormulaCategory.Date)
        {
            LocalName = () => FormulaNames.DAYS,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var to = args.Number(0);
        var from = args.Number(1);
        if (!FormulaCalendar.TryRead(to, out var end) || !FormulaCalendar.TryRead(from, out var start)) return SheetValue.FromError(SheetError.Number);
        return SheetValue.FromNumber(end.Serial - start.Serial);
    }
}
