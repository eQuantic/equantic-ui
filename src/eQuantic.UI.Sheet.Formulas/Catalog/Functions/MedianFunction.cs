using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>MEDIAN</c>: the middle number of those its arguments hold, the mean of the middle two when their count is
/// even; <c>#NUM!</c> when they hold none.</summary>
internal static class MedianFunction
{
    public static FormulaFunction Create() =>
        new("MEDIAN", [new FormulaParameter("number1", Reading: FormulaReading.Values),
            new FormulaParameter("number2", Optional: true, Repeating: true, Reading: FormulaReading.Values)], Evaluate, FormulaCategory.Statistics)
        {
            LocalName = () => FormulaNames.MEDIAN,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var numbers = args.AllNumbers();
        if (numbers.Count == 0) return SheetValue.FromError(SheetError.Number);
        numbers.Sort((a, b) => a.CompareTo(b));
        var middle = numbers.Count / 2;
        return SheetValue.FromNumber(numbers.Count % 2 == 1 ? numbers[middle] : (numbers[middle - 1] + numbers[middle]) / 2);
    }
}
