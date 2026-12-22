using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// <c>XLOOKUP</c>: what the return array holds on the line where the lookup array holds the value searched for, a row or a
/// column of it as the lookup array runs; where there is none, the value given for that, or <c>#N/A</c>. The two arrays are
/// as long as each other along the lookup.
/// </summary>
internal static class XLookupFunction
{
    public static FormulaFunction Create() =>
        new("XLOOKUP", [new FormulaParameter("lookup_value"),
            new FormulaParameter("lookup_array", Reading: FormulaReading.Values),
            new FormulaParameter("return_array", Reading: FormulaReading.Values),
            new FormulaParameter("if_not_found", Optional: true), new FormulaParameter("match_mode", Optional: true),
            new FormulaParameter("search_mode", Optional: true)], Evaluate, FormulaCategory.Lookup)
        {
            LocalName = () => FormulaNames.XLOOKUP,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var lookup = args.LookupValue(0);
        var keys = FormulaTable.Of(args, 1, out var error);
        if (keys is null) return error;
        var answers = FormulaTable.Of(args, 2, out error);
        if (answers is null) return error;
        var mode = args.Option(4, 0);
        var order = args.Option(5, 1);
        if (args.Error != SheetError.None) return SheetValue.Empty;
        if (!FormulaSearch.Reads(mode, order)) return SheetValue.FromError(SheetError.Value);
        if (keys.Rows > 1 && keys.Cols > 1) return SheetValue.FromError(SheetError.Value);
        var down = keys.Rows > 1 || (keys.Cols == 1 && answers.Rows == 1);
        if (down ? answers.Rows != keys.Rows : answers.Cols != keys.Cols) return SheetValue.FromError(SheetError.Value);
        var at = new FormulaSearch(keys.Vector(), args.Coercion).Find(lookup, mode, order);
        if (at >= 0) return down ? answers.Slice(at, -1) : answers.Slice(-1, at);
        if (lookup.Kind == SheetValueKind.Error) return lookup;
        return args.IsMissing(3) ? SheetValue.FromError(SheetError.NotAvailable) : args.Argument(3);
    }
}
