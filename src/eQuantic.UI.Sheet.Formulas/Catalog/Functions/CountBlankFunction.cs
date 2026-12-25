using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>COUNTBLANK</c>: how many cells of a range hold nothing, or an empty text. Only a reference has cells to count: any other argument is <c>#VALUE!</c>.</summary>
internal static class CountBlankFunction
{
    public static FormulaFunction Create() =>
        new("COUNTBLANK", [new FormulaParameter("range", Reading: FormulaReading.Values)], Evaluate, FormulaCategory.Statistics)
        {
            LocalName = () => FormulaNames.COUNTBLANK,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        if (!args.IsReference(0)) return SheetValue.FromError(SheetError.Value);
        var filled = 0;
        foreach (var value in args.Values(0))
            if (value.Kind != SheetValueKind.Text || value.Text.Length > 0) filled++;
        return SheetValue.FromNumber(args.Size(0) - filled);
    }
}
