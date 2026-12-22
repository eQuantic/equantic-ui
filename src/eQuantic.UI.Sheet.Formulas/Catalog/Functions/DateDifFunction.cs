using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>DATEDIF</c>: the whole years (<c>Y</c>), months (<c>M</c>) or days (<c>D</c>) from one date to another, the
/// months past the years (<c>YM</c>), the days past the months (<c>MD</c>) or past the years (<c>YD</c>).
/// <c>#NUM!</c> when the first date is after the second, or for a unit that is none of them.</summary>
internal static class DateDifFunction
{
    public static FormulaFunction Create() =>
        new("DATEDIF", [new FormulaParameter("start_date"), new FormulaParameter("end_date"), new FormulaParameter("unit")], Evaluate, FormulaCategory.Date)
        {
            LocalName = () => FormulaNames.DATEDIF,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var from = args.Number(0);
        var to = args.Number(1);
        var unit = args.Value(2);
        if (unit.Kind == SheetValueKind.Error) return unit;
        if (unit.Kind != SheetValueKind.Text) return SheetValue.FromError(SheetError.Number);
        if (!FormulaCalendar.TryDay(from, out var start) || !FormulaCalendar.TryDay(to, out var end) || start.Serial > end.Serial) return SheetValue.FromError(SheetError.Number);
        // A month is complete when the day of the month is reached.
        var months = (end.Year - start.Year) * 12 + end.Month - start.Month - (end.Day < start.Day ? 1 : 0);
        switch (unit.Text.ToUpperInvariant())
        {
            case "Y":
                return SheetValue.FromNumber(months / 12);
            case "M":
                return SheetValue.FromNumber(months);
            case "D":
                return SheetValue.FromNumber(end.Serial - start.Serial);
            case "YM":
                return SheetValue.FromNumber(months % 12);
            case "MD":
                if (end.Day >= start.Day) return SheetValue.FromNumber(end.Day - start.Day);
                // The start's day in the month before the end's, which a shorter month rolls past.
                FormulaCalendar.TrySerial(end.Year, end.Month - 1, start.Day, out var monthly);
                return SheetValue.FromNumber(end.Serial - monthly);
            case "YD":
                FormulaCalendar.TrySerial(end.Year, start.Month, start.Day, out var yearly);
                if (yearly > end.Serial)
                {
                    // 29 February is the 28th in a year before that has none, where this year's is the first of March.
                    var last = DateTime.DaysInMonth(end.Year - 1, start.Month);
                    FormulaCalendar.TrySerial(end.Year - 1, start.Month, Math.Min(start.Day, last), out yearly);
                }
                return SheetValue.FromNumber(end.Serial - yearly);
            default:
                return SheetValue.FromError(SheetError.Number);
        }
    }
}
