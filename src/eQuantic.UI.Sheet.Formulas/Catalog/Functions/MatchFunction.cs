using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// <c>MATCH</c>: the place, from 1, of the value searched for in one row or one column: with 0 the first equal one, with 1,
/// which is what leaving the type out means, the last not above it in values sorted upwards, and with -1 the smallest not
/// below it in values sorted downwards. <c>#N/A</c> where there is none, and for a range of more than one row and column.
/// </summary>
internal static class MatchFunction
{
    public static FormulaFunction Create() =>
        new("MATCH", [new FormulaParameter("lookup_value"),
            new FormulaParameter("lookup_array", Reading: FormulaReading.Values),
            new FormulaParameter("match_type", Optional: true)], Evaluate, FormulaCategory.Lookup)
        {
            LocalName = () => FormulaNames.MATCH,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var lookup = args.LookupValue(0);
        var keys = FormulaTable.Of(args, 1, out var error);
        if (keys is null) return error;
        // A type left out after its comma is 0, and no type at all is 1.
        var type = args.Count < 3 ? 1 : args.IsMissing(2) ? 0 : Math.Sign(args.Number(2));
        if (args.Error != SheetError.None) return SheetValue.Empty;
        if (keys.Rows > 1 && keys.Cols > 1) return SheetValue.FromError(SheetError.NotAvailable);
        if (type != 0 && lookup.Kind == SheetValueKind.Error) return lookup;
        var search = new FormulaSearch(keys.Vector(), args.Coercion);
        var at = type == 0 ? search.Exact(lookup, wildcards: true, fromEnd: false)
            : type > 0 ? search.Ascending(lookup)
            : search.Descending(lookup);
        if (at >= 0) return SheetValue.FromNumber(at + 1);
        return lookup.Kind == SheetValueKind.Error ? lookup : SheetValue.FromError(SheetError.NotAvailable);
    }
}
