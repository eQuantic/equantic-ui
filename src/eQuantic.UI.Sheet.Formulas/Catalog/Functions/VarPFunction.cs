using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>VAR.P</c>: the variance of a whole population; <c>#DIV/0!</c> when there is no number.</summary>
internal static class VarPFunction
{
    public static FormulaFunction Create() =>
        new("VAR.P", [new FormulaParameter("number1", Reading: FormulaReading.Values),
            new FormulaParameter("number2", Optional: true, Repeating: true, Reading: FormulaReading.Values)], Evaluate, FormulaCategory.Statistics)
        {
            LocalName = () => FormulaNames.VAR_P,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        return VarSFunction.Variance(args.AllNumbers(), false);
    }
}
