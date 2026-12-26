using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>SECOND</c>: the second of a time, 0 to 59, from its serial; <c>#NUM!</c> outside the calendar.</summary>
internal static class SecondFunction
{
    public static FormulaFunction Create() =>
        new("SECOND", [new FormulaParameter("serial_number")], Evaluate, FormulaCategory.Date)
        {
            LocalName = () => FormulaNames.SECOND,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        if (!FormulaCalendar.TryRead(args.Number(0), out var moment)) return SheetValue.FromError(SheetError.Number);
        return SheetValue.FromNumber(moment.Second);
    }
}
