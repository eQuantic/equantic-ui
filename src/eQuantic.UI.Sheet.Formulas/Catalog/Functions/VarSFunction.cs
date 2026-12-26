using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>VAR.S</c>: the variance of a sample, the squares of the distances from the mean over one less than the
/// count; <c>#DIV/0!</c> under two numbers.</summary>
internal static class VarSFunction
{
    /// <summary>The part of the sum of the squares under which what is left of it is too little to answer from. Excel writes
    /// its own nowhere: any from 0.0035 to 0.02 gives every answer Excel for the web gave.</summary>
    private const double CloseTogether = 0.01;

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
    /// <remarks>
    /// Excel takes it from the sum of the numbers and the sum of their squares, whose difference keeps few digits when the
    /// numbers are close to each other beside their size, so there it sums the squares of the distances from the mean. The two
    /// differ in the last digits, and an answer keeps Excel's by taking the way Excel took.
    /// </remarks>
    internal static SheetValue Variance(List<double> numbers, bool sample)
    {
        var count = numbers.Count;
        if (count < (sample ? 2 : 1)) return SheetValue.FromError(SheetError.DivideByZero);
        var total = 0.0;
        var squares = 0.0;
        foreach (var number in numbers)
        {
            total += number;
            squares += number * number;
        }
        var spread = squares - total * total / count;
        if (spread >= squares * CloseTogether)
        {
            return SheetValue.FromNumber(sample
                ? spread / (count - 1)
                : (count * squares - total * total) / ((double)count * count));
        }
        var mean = total / count;
        var distances = 0.0;
        foreach (var number in numbers) distances += (number - mean) * (number - mean);
        return SheetValue.FromNumber(distances / (sample ? count - 1 : count));
    }
}
