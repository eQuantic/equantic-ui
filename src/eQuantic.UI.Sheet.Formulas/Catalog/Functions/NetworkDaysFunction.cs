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
        var from = args.Number(0);
        var to = args.Number(1);
        var holidays = new HashSet<int>();
        var problem = Holidays(args, holidays);
        if (!FormulaCalendar.TryRead(from, out var start) || !FormulaCalendar.TryRead(to, out var end)) return SheetValue.FromError(SheetError.Number);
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
    /// once, a weekend's left out. A cell of a range that holds no number or date is <c>#VALUE!</c>, while a value
    /// written in the call is read as a date.</summary>
    internal static SheetError Holidays(FormulaArguments args, HashSet<int> holidays)
    {
        if (args.IsMissing(2)) return SheetError.None;
        var values = args.IsList(2) ? args.Values(2) : [SheetValue.FromNumber(args.Number(2))];
        foreach (var value in values)
        {
            if (value.Kind == SheetValueKind.Error) return value.Error;
            if (!value.IsNumeric) return SheetError.Value;
            if (!FormulaCalendar.TryRead(value.Number, out var day)) return SheetError.Number;
            if (!FormulaCalendar.IsWeekendDay(day.Serial)) holidays.Add(day.Serial);
        }
        return SheetError.None;
    }
}
