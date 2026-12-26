using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>EDATE</c>: the date a count of months after another, or before where negative, on the same day of the month,
/// or on the last one of a month that holds fewer.</summary>
internal static class EDateFunction
{
    public static FormulaFunction Create() =>
        new("EDATE", [new FormulaParameter("start_date"), new FormulaParameter("months")], Evaluate, FormulaCategory.Date)
        {
            LocalName = () => FormulaNames.EDATE,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var start = args.StrictNumber(0);
        var months = Math.Truncate(args.StrictNumber(1));
        if (!FormulaCalendar.TryDay(start, out var day) || !day.TryMonthsAfter(months, false, out var serial)) return SheetValue.FromError(SheetError.Number);
        return SheetValue.FromSerial(serial);
    }
}
