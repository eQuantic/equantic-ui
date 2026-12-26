using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>WORKDAY</c>: the date a count of working days after another, or before where negative, a working day being
/// no Saturday, no Sunday and no holiday of the third argument. A count that is no whole number is rounded down, and one of 0
/// is the date itself.</summary>
internal static class WorkDayFunction
{
    public static FormulaFunction Create() =>
        new("WORKDAY", [new FormulaParameter("start_date"), new FormulaParameter("days"), new FormulaParameter("holidays", Optional: true, Reading: FormulaReading.Values)], Evaluate, FormulaCategory.Date)
        {
            LocalName = () => FormulaNames.WORKDAY,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var from = args.StrictNumber(0);
        var days = Math.Floor(args.StrictNumber(1));
        var holidays = new HashSet<int>();
        var problem = NetworkDaysFunction.Holidays(args, holidays);
        if (!FormulaCalendar.TryDay(from, out var start) || Math.Abs(days) > FormulaCalendar.LastSerial) return SheetValue.FromError(SheetError.Number);
        if (problem != SheetError.None) return SheetValue.FromError(problem);
        var serial = start.Serial;
        var step = days < 0 ? -1 : 1;
        var left = Math.Abs(days);
        while (left > 0)
        {
            serial += step;
            if (serial < 0 || serial > FormulaCalendar.LastSerial) return SheetValue.FromError(SheetError.Number);
            if (!FormulaCalendar.IsWeekendDay(serial) && !holidays.Contains(serial)) left--;
        }
        return SheetValue.FromSerial(serial);
    }
}
