using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>TIMEVALUE</c>: the fraction of a day the time of a text is in the culture, its date left out;
/// <c>#VALUE!</c> for anything that is no such text, a time cell included.</summary>
internal static class TimeValueFunction
{
    public static FormulaFunction Create() =>
        new("TIMEVALUE", [new FormulaParameter("time_text")], Evaluate, FormulaCategory.Date)
        {
            LocalName = () => FormulaNames.TIMEVALUE,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var moment = args.Moment(0);
        return SheetValue.FromSerial(moment - Math.Floor(moment));
    }
}
