using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>NETWORKDAYS</c>: the days from one date to another, both included, that are no Saturday, no Sunday and no
/// holiday of the third argument; negative when the second date is before the first.</summary>
internal static class NetworkDaysFunction
{
    public static FormulaFunction Create() =>
        new("NETWORKDAYS", [new FormulaParameter("start_date"), new FormulaParameter("end_date"), new FormulaParameter("holidays", Optional: true, Reading: FormulaReading.Values)], Evaluate, FormulaCategory.Date)
        {
            LocalName = () => FormulaNames.NETWORKDAYS,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var from = args.StrictNumber(0);
        var to = args.StrictNumber(1);
        var holidays = new HashSet<int>();
        var problem = Holidays(args, holidays);
        if (!FormulaCalendar.TryDay(from, out var start) || !FormulaCalendar.TryDay(to, out var end)) return SheetValue.FromError(SheetError.Number);
        if (problem != SheetError.None) return SheetValue.FromError(problem);
        var first = Math.Min(start.Serial, end.Serial);
        var last = Math.Max(start.Serial, end.Serial);
        // Every whole week holds five working days; only what is left over is walked.
        var weeks = (last - first + 1) / 7;
        var count = weeks * 5;
        for (var serial = first + weeks * 7; serial <= last; serial++)
            if (!FormulaCalendar.IsWeekendDay(serial)) count++;
        foreach (var holiday in holidays)
            if (holiday >= first && holiday <= last) count--;
        return SheetValue.FromNumber(start.Serial <= end.Serial ? count : -count);
    }

    /// <summary>The working days the third argument of <c>NETWORKDAYS</c> and <c>WORKDAY</c> names as holidays, each
    /// once, a weekend's left out. A text is read as a date, a cell's too, and one that is none is <c>#VALUE!</c>, as a
    /// boolean is.</summary>
    internal static SheetError Holidays(FormulaArguments args, HashSet<int> holidays)
    {
        if (args.IsMissing(2)) return SheetError.None;
        foreach (var value in args.Values(2))
        {
            var error = args.Coercion.ToStrictNumber(value, out var number);
            if (error != SheetError.None) return error;
            if (!FormulaCalendar.TryDay(number, out var day)) return SheetError.Number;
            if (!FormulaCalendar.IsWeekendDay(day.Serial)) holidays.Add(day.Serial);
        }
        return SheetError.None;
    }
}
