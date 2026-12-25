using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>COUNTIFS</c>: how many places meet every criteria of its pairs, all of whose ranges have one shape.</summary>
internal static class CountIfsFunction
{
    public static FormulaFunction Create() =>
        new("COUNTIFS", [new FormulaParameter("criteria_range1", Repeating: true, Reading: FormulaReading.Values),
            new FormulaParameter("criteria1", Repeating: true)], Evaluate, FormulaCategory.Statistics)
        {
            LocalName = () => FormulaNames.COUNTIFS,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var conditions = new FormulaConditions();
        var error = conditions.AddPairs(args, 0);
        if (error != SheetError.None) return SheetValue.FromError(error);
        return SheetValue.FromNumber(conditions.Count());
    }
}
