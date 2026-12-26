using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>TIME</c>: the fraction of a day an hour, a minute and a second are, past a day wrapping around; <c>#NUM!</c>
/// for one above 32767, or for a time before midnight.</summary>
internal static class TimeFunction
{
    public static FormulaFunction Create() =>
        new("TIME", [new FormulaParameter("hour"), new FormulaParameter("minute"), new FormulaParameter("second")], Evaluate, FormulaCategory.Date)
        {
            LocalName = () => FormulaNames.TIME,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var hour = Math.Truncate(args.Number(0));
        var minute = Math.Truncate(args.Number(1));
        var second = Math.Truncate(args.Number(2));
        if (hour > 32767 || minute > 32767 || second > 32767) return SheetValue.FromError(SheetError.Number);
        var days = (hour * 3600 + minute * 60 + second) / 86400;
        if (days < 0) return SheetValue.FromError(SheetError.Number);
        return SheetValue.FromSerial(days - Math.Floor(days));
    }
}
