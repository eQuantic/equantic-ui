using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>YEAR</c>: the year of a date, from its serial; <c>#NUM!</c> outside the calendar.</summary>
internal static class YearFunction
{
    public static FormulaFunction Create() =>
        new("YEAR", [new FormulaParameter("serial_number")], Evaluate, FormulaCategory.Date)
        {
            LocalName = () => FormulaNames.YEAR,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        if (!FormulaCalendar.TryRead(args.Number(0), out var moment)) return SheetValue.FromError(SheetError.Number);
        return SheetValue.FromNumber(moment.Year);
    }
}
