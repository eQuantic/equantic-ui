using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>SUM</c>: the sum of every number its arguments hold. Texts, booleans and empty cells of a range are skipped; the same written in the call are read as numbers.</summary>
internal static class SumFunction
{
    public static FormulaFunction Create() =>
        new("SUM", [new FormulaParameter("number1"), new FormulaParameter("number2", Optional: true, Repeating: true)], Evaluate, FormulaCategory.Math);

    private static SheetValue Evaluate(FormulaArguments args)
    {
        var total = 0.0;
        for (var i = 0; i < args.Count; i++)
            foreach (var number in args.Numbers(i)) total += number;
        return SheetValue.FromNumber(total);
    }
}
