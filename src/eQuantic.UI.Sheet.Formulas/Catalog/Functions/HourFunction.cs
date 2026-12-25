using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>HOUR</c>: the hour of a time, 0 to 23, from its serial; <c>#NUM!</c> outside the calendar.</summary>
internal static class HourFunction
{
    public static FormulaFunction Create() =>
        new("HOUR", [new FormulaParameter("serial_number")], Evaluate, FormulaCategory.Date)
        {
            LocalName = () => FormulaNames.HOUR,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        if (!FormulaCalendar.TryRead(args.Number(0), out var moment)) return SheetValue.FromError(SheetError.Number);
        return SheetValue.FromNumber(moment.Hour);
    }
}
