using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>DATEVALUE</c>: the serial of the date a text is in the culture, its time of day left out; <c>#VALUE!</c>
/// for anything that is no such text, a date cell included.</summary>
internal static class DateValueFunction
{
    public static FormulaFunction Create() =>
        new("DATEVALUE", [new FormulaParameter("date_text")], Evaluate, FormulaCategory.Date)
        {
            LocalName = () => FormulaNames.DATEVALUE,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        return SheetValue.FromSerial(Math.Floor(args.Moment(0)));
    }
}
