using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>WEEKNUM</c>: the week of its year a date is in, the week that holds 1 January being the first and starting
/// on the day the second argument says, Sunday when left out; 21 is ISO's week, whose first holds the year's first
/// Thursday. Of the types that name no day, 0, 3 to 10 and 18 to 20 are <c>#NUM!</c>, and Excel takes any other for
/// Sunday.</summary>
internal static class WeekNumFunction
{
    public static FormulaFunction Create() =>
        new("WEEKNUM", [new FormulaParameter("serial_number"), new FormulaParameter("return_type", Optional: true)], Evaluate, FormulaCategory.Date)
        {
            LocalName = () => FormulaNames.WEEKNUM,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var number = args.StrictNumber(0);
        var type = args.Count > 1 ? Math.Floor(args.StrictNumber(1)) : 1;
        if (args.Error != SheetError.None) return SheetValue.Empty;
        if (!FormulaCalendar.TryDay(number, out var day)) return SheetValue.FromError(SheetError.Number);
        if (type == 21) return SheetValue.FromNumber(IsoWeek(day));
        if (type == 0 || (type >= 3 && type <= 10) || (type >= 18 && type <= 20)) return SheetValue.FromError(SheetError.Number);
        var first = FormulaCalendar.FirstDayOf(type);
        if (first < 0) first = FormulaCalendar.FirstDayOf(1);
        FormulaCalendar.TrySerial(day.Year, 1, 1, out var january);
        FormulaCalendar.TryDay(january, out var start);
        var before = (start.SinceMonday - first + 7) % 7;
        return SheetValue.FromNumber(Math.Floor((day.Serial - january + before) / 7d) + 1);
    }

    /// <summary>The week of the year the Thursday of the date's week is in. A week whose Thursday is before 1900 is the
    /// 52nd of 1899.</summary>
    private static int IsoWeek(FormulaCalendar day)
    {
        var thursday = day.Serial - day.SinceMonday + 3;
        if (thursday < 1) return 52;
        FormulaCalendar.TryDay(thursday, out var middle);
        FormulaCalendar.TrySerial(middle.Year, 1, 1, out var january);
        return (thursday - january) / 7 + 1;
    }
}
