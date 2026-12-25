using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>STDEV.P</c>: the standard deviation of a whole population, the root of <c>VAR.P</c>.</summary>
internal static class StdevPFunction
{
    public static FormulaFunction Create() =>
        new("STDEV.P", [new FormulaParameter("number1", Reading: FormulaReading.Values),
            new FormulaParameter("number2", Optional: true, Repeating: true, Reading: FormulaReading.Values)], Evaluate, FormulaCategory.Statistics)
        {
            LocalName = () => FormulaNames.STDEV_P,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var variance = VarSFunction.Variance(args.AllNumbers(), false);
        return variance.Kind == SheetValueKind.Number ? SheetValue.FromNumber(Math.Sqrt(variance.Number)) : variance;
    }
}
