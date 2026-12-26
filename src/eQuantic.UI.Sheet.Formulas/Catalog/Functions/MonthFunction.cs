using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>MONTH</c>: the month of a date, 1 to 12, from its serial; <c>#NUM!</c> outside the calendar.</summary>
internal static class MonthFunction
{
    public static FormulaFunction Create() =>
        new("MONTH", [new FormulaParameter("serial_number")], Evaluate, FormulaCategory.Date)
        {
            LocalName = () => FormulaNames.MONTH,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        if (!FormulaCalendar.TryRead(args.Number(0), out var moment)) return SheetValue.FromError(SheetError.Number);
        return SheetValue.FromNumber(moment.Month);
    }
}
