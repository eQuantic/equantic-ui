using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>XMATCH</c>: the place, from 1, of the value searched for in one row or one column, searched as its mode and
/// its order say (<see cref="FormulaSearch.Find"/>).</summary>
internal static class XMatchFunction
{
    public static FormulaFunction Create() =>
        new("XMATCH", [new FormulaParameter("lookup_value"),
            new FormulaParameter("lookup_array", Reading: FormulaReading.Values),
            new FormulaParameter("match_mode", Optional: true), new FormulaParameter("search_mode", Optional: true)],
            Evaluate, FormulaCategory.Lookup)
        {
            LocalName = () => FormulaNames.XMATCH,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var lookup = args.LookupValue(0);
        var keys = FormulaTable.Of(args, 1, out var error);
        if (keys is null) return error;
        var mode = args.Option(2, 0);
        var order = args.Option(3, 1);
        if (args.Error != SheetError.None) return SheetValue.Empty;
        if (!FormulaSearch.Reads(mode, order)) return SheetValue.FromError(SheetError.Value);
        if (keys.Rows > 1 && keys.Cols > 1) return SheetValue.FromError(SheetError.Value);
        var at = new FormulaSearch(keys.Vector(), args.Coercion).Find(lookup, mode, order);
        if (at >= 0) return SheetValue.FromNumber(at + 1);
        return lookup.Kind == SheetValueKind.Error ? lookup : SheetValue.FromError(SheetError.NotAvailable);
    }
}
