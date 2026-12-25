using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>DATE</c>: the serial of a year, a month and a day, each cut to a whole number: a year below 1900 counts from
/// 1900, and a month or a day outside its range rolls into the next or the one before. <c>#NUM!</c> outside the
/// calendar.</summary>
internal static class DateFunction
{
    public static FormulaFunction Create() =>
        new("DATE", [new FormulaParameter("year"), new FormulaParameter("month"), new FormulaParameter("day")], Evaluate, FormulaCategory.Date)
        {
            LocalName = () => FormulaNames.DATE,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var year = Math.Floor(args.Number(0));
        var month = Math.Floor(args.Number(1));
        var day = Math.Floor(args.Number(2));
        if (year < 0 || year >= 10000) return SheetValue.FromError(SheetError.Number);
        if (year < 1900) year += 1900;
        if (!FormulaCalendar.TrySerial(year, month, day, out var serial)) return SheetValue.FromError(SheetError.Number);
        return SheetValue.FromSerial(serial);
    }
}
