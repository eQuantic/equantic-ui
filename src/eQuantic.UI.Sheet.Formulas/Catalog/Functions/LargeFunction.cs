using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>LARGE</c>: the number that stands k-th from the largest, k rounded up; <c>#NUM!</c> when there is no such
/// place.</summary>
internal static class LargeFunction
{
    public static FormulaFunction Create() =>
        new("LARGE", [new FormulaParameter("array", Reading: FormulaReading.Values),
            new FormulaParameter("k")], Evaluate, FormulaCategory.Statistics)
        {
            LocalName = () => FormulaNames.LARGE,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        return Nth(args, true);
    }

    /// <summary>The k-th number of the first argument, counted from the largest or from the smallest. Excel rounds a k
    /// that is no whole number away from the end it counts from: up for <c>LARGE</c>, down for <c>SMALL</c>.</summary>
    internal static SheetValue Nth(FormulaArguments args, bool largest)
    {
        var numbers = args.Numbers(0);
        var place = args.Number(1);
        if (place < 1 || place > numbers.Count) return SheetValue.FromError(SheetError.Number);
        var k = largest ? Math.Ceiling(place) : Math.Floor(place);
        numbers.Sort((a, b) => a.CompareTo(b));
        return SheetValue.FromNumber(numbers[largest ? numbers.Count - (int)k : (int)k - 1]);
    }
}
