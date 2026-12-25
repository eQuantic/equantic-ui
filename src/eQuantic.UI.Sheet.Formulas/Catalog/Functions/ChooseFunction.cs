using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>CHOOSE</c>: the value at the place its first argument names, from 1; the others are never read. A range
/// chosen stays a range, so <c>SUM(CHOOSE(2,A1:B1,C1:D1))</c> sums it.</summary>
internal static class ChooseFunction
{
    public static FormulaFunction Create() =>
        new("CHOOSE", [new FormulaParameter("index_num"), new FormulaParameter("value1"),
            new FormulaParameter("value2", Optional: true, Repeating: true)], Evaluate, FormulaCategory.Lookup)
        {
            LocalName = () => FormulaNames.CHOOSE,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var index = args.Integer(0);
        if (args.Error != SheetError.None) return SheetValue.Empty;
        if (index < 1 || index >= args.Count) return SheetValue.FromError(SheetError.Value);
        return args.Argument(index);
    }
}
