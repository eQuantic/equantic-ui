using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>WEEKDAY</c>: the day of the week of a date, numbered as the second argument says: from Sunday as 1 when left
/// out; <c>#NUM!</c> for a type Excel does not have.</summary>
internal static class WeekdayFunction
{
    public static FormulaFunction Create() =>
        new("WEEKDAY", [new FormulaParameter("serial_number"), new FormulaParameter("return_type", Optional: true)], Evaluate, FormulaCategory.Date)
        {
            LocalName = () => FormulaNames.WEEKDAY,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var number = args.Number(0);
        var type = args.Count > 1 ? args.Integer(1) : 1;
        if (!FormulaCalendar.TryRead(number, out var day)) return SheetValue.FromError(SheetError.Number);
        // Type 3 is Monday as 0.
        if (type == 3) return SheetValue.FromNumber(day.SinceMonday);
        var first = FormulaCalendar.FirstDayOf(type);
        if (first < 0) return SheetValue.FromError(SheetError.Number);
        return SheetValue.FromNumber((day.SinceMonday - first + 7) % 7 + 1);
    }
}
