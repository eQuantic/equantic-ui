using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>MODE.SNGL</c>: the number its arguments hold most often, the first of them to appear when several do;
/// <c>#N/A</c> when none appears twice.</summary>
internal static class ModeSnglFunction
{
    public static FormulaFunction Create() =>
        new("MODE.SNGL", [new FormulaParameter("number1", Reading: FormulaReading.Values),
            new FormulaParameter("number2", Optional: true, Repeating: true, Reading: FormulaReading.Values)], Evaluate, FormulaCategory.Statistics)
        {
            LocalName = () => FormulaNames.MODE_SNGL,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var numbers = args.AllNumbers();
        var seen = new Dictionary<double, int>();
        var most = 1;
        foreach (var number in numbers)
        {
            var times = seen.TryGetValue(number, out var before) ? before + 1 : 1;
            seen[number] = times;
            most = Math.Max(most, times);
        }
        if (most > 1)
        {
            foreach (var number in numbers)
                if (seen[number] == most) return SheetValue.FromNumber(number);
        }
        return SheetValue.FromError(SheetError.NotAvailable);
    }
}
