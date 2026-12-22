namespace eQuantic.UI.Sheet.Formulas;

/// <summary>The dates of the third tier, over Excel's serials (#989). Like <see cref="FormulaTierOne"/> it builds the list
/// and nothing else.</summary>
internal static class FormulaTierThree
{
    public static List<FormulaFunction> Functions() =>
    [
        DateFunction.Create(),
        TimeFunction.Create(),
        YearFunction.Create(),
        MonthFunction.Create(),
        DayFunction.Create(),
        HourFunction.Create(),
        MinuteFunction.Create(),
        SecondFunction.Create(),
        TodayFunction.Create(),
        NowFunction.Create(),
        WeekdayFunction.Create(),
        WeekNumFunction.Create(),
        EDateFunction.Create(),
        EoMonthFunction.Create(),
        DateDifFunction.Create(),
        DaysFunction.Create(),
        NetworkDaysFunction.Create(),
        WorkDayFunction.Create(),
        DateValueFunction.Create(),
        TimeValueFunction.Create(),
    ];
}
