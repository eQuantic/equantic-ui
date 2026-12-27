using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>COUNTIF</c>: how many places of the range meet the criteria.</summary>
internal static class CountIfFunction
{
    public static FormulaFunction Create() =>
        new("COUNTIF", [new FormulaParameter("range", Reading: FormulaReading.Values),
            new FormulaParameter("criteria")], Evaluate, FormulaCategory.Statistics)
        {
            LocalName = () => FormulaNames.COUNTIF,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var conditions = new FormulaConditions();
        var error = conditions.Add(args, 0, 1);
        if (error != SheetError.None) return SheetValue.FromError(error);
        return SheetValue.FromNumber(conditions.Count());
    }
}
