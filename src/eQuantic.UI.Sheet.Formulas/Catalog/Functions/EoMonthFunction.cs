using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>EOMONTH</c>: the last day of the month a count of months after a date's, or before where negative.</summary>
internal static class EoMonthFunction
{
    public static FormulaFunction Create() =>
        new("EOMONTH", [new FormulaParameter("start_date"), new FormulaParameter("months")], Evaluate, FormulaCategory.Date)
        {
            LocalName = () => FormulaNames.EOMONTH,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var start = args.StrictNumber(0);
        var months = Math.Truncate(args.StrictNumber(1));
        if (!FormulaCalendar.TryDay(start, out var day) || !day.TryMonthsAfter(months, true, out var serial)) return SheetValue.FromError(SheetError.Number);
        return SheetValue.FromSerial(serial);
    }
}
