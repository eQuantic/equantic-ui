using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>COUNT</c>: how many of its arguments are numbers. In a range only numbers and dates count; written in the call, whatever arithmetic would read as a number does (a boolean, <c>"2"</c>).</summary>
internal static class CountFunction
{
    public static FormulaFunction Create() =>
        new("COUNT", [new FormulaParameter("value1"), new FormulaParameter("value2", Optional: true, Repeating: true)], Evaluate, FormulaCategory.Statistics);

    private static SheetValue Evaluate(FormulaArguments args)
    {
        var count = 0;
        for (var i = 0; i < args.Count; i++)
        {
            if (!args.IsReference(i))
            {
                if (args.ReadsAsNumber(i)) count++;
                continue;
            }
            foreach (var value in args.Values(i))
                if (value.IsNumeric) count++;
        }
        return SheetValue.FromNumber(count);
    }
}
