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

    /// <summary>The k-th number of the first argument, counted from the largest or from the smallest.</summary>
    internal static SheetValue Nth(FormulaArguments args, bool largest)
    {
        var numbers = args.Numbers(0);
        var k = Math.Ceiling(args.Number(1));
        if (k < 1 || k > numbers.Count) return SheetValue.FromError(SheetError.Number);
        numbers.Sort((a, b) => a.CompareTo(b));
        var place = largest ? numbers.Count - (int)k : (int)k - 1;
        return SheetValue.FromNumber(numbers[place]);
    }
}
