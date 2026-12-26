using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>MINUTE</c>: the minute of a time, 0 to 59, from its serial; <c>#NUM!</c> outside the calendar.</summary>
internal static class MinuteFunction
{
    public static FormulaFunction Create() =>
        new("MINUTE", [new FormulaParameter("serial_number")], Evaluate, FormulaCategory.Date)
        {
            LocalName = () => FormulaNames.MINUTE,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        if (!FormulaCalendar.TryRead(args.Number(0), out var moment)) return SheetValue.FromError(SheetError.Number);
        return SheetValue.FromNumber(moment.Minute);
    }
}
