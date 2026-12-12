using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>COUNTA</c>: how many of its arguments hold anything, errors and empty texts included.</summary>
internal static class CountAFunction
{
    public static FormulaFunction Create() =>
        new("COUNTA", [new FormulaParameter("value1"), new FormulaParameter("value2", Optional: true, Repeating: true)], Evaluate, FormulaCategory.Statistics);

    private static SheetValue Evaluate(FormulaArguments args)
    {
        var count = 0;
        for (var i = 0; i < args.Count; i++) count += args.Values(i).Count;
        return SheetValue.FromNumber(count);
    }
}
