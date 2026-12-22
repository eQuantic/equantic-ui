using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>VAR.S</c>: the variance of a sample, the squares of the distances from the mean over one less than the
/// count; <c>#DIV/0!</c> under two numbers.</summary>
internal static class VarSFunction
{
    public static FormulaFunction Create() =>
        new("VAR.S", [new FormulaParameter("number1", Reading: FormulaReading.Values),
            new FormulaParameter("number2", Optional: true, Repeating: true, Reading: FormulaReading.Values)], Evaluate, FormulaCategory.Statistics)
        {
            LocalName = () => FormulaNames.VAR_S,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        return Variance(args.AllNumbers(), true);
    }

    /// <summary>The variance of <paramref name="numbers"/>, a sample's or a whole population's, which the four functions of
    /// spread answer from.</summary>
    internal static SheetValue Variance(List<double> numbers, bool sample)
    {
        var count = numbers.Count;
        if (count < (sample ? 2 : 1)) return SheetValue.FromError(SheetError.DivideByZero);
        var total = 0.0;
        foreach (var number in numbers) total += number;
        var mean = total / count;
        var squares = 0.0;
        foreach (var number in numbers) squares += (number - mean) * (number - mean);
        return SheetValue.FromNumber(squares / (sample ? count - 1 : count));
    }
}
