using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>STDEV.S</c>: the standard deviation of a sample, the root of <c>VAR.S</c>.</summary>
internal static class StdevSFunction
{
    public static FormulaFunction Create() =>
        new("STDEV.S", [new FormulaParameter("number1", Reading: FormulaReading.Values),
            new FormulaParameter("number2", Optional: true, Repeating: true, Reading: FormulaReading.Values)], Evaluate, FormulaCategory.Statistics)
        {
            LocalName = () => FormulaNames.STDEV_S,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var variance = VarSFunction.Variance(args.AllNumbers(), true);
        return variance.Kind == SheetValueKind.Number ? SheetValue.FromNumber(Math.Sqrt(variance.Number)) : variance;
    }
}
