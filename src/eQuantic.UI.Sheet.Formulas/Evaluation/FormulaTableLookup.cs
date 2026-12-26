using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// <c>VLOOKUP</c> and <c>HLOOKUP</c> (#989), which are one lookup turned on its side: the value is searched in the table's
/// first column or row, and what stands on the line found in the column or row the call names is the answer. The search is
/// approximate, over values sorted upwards, unless the call's last argument is false, or left out after its comma.
/// </summary>
internal sealed class FormulaTableLookup
{
    /// <summary>Whether the table is searched down its first column, as <c>VLOOKUP</c> does.</summary>
    private readonly bool _down;

    public FormulaTableLookup(bool down) => _down = down;

    public FormulaOperand Evaluate(FormulaArguments args)
    {
        var lookup = args.LookupValue(0);
        if (lookup.Kind == SheetValueKind.Error) return lookup;
        var table = FormulaTable.Of(args, 1, out var error);
        if (table is null) return error;
        var line = args.Integer(2);
        var approximate = args.Count < 4 || (!args.IsMissing(3) && args.Boolean(3));
        if (args.Error != SheetError.None) return SheetValue.Empty;
        if (line < 1) return SheetValue.FromError(SheetError.Value);
        if (line > (_down ? table.Cols : table.Rows)) return SheetValue.FromError(SheetError.Reference);
        var search = new FormulaSearch(_down ? table.FirstColumn() : table.FirstRow(), args.Coercion);
        var at = approximate ? search.Ascending(lookup) : search.Exact(lookup, wildcards: true, fromEnd: false);
        if (at < 0) return SheetValue.FromError(SheetError.NotAvailable);
        return _down ? table.At(at, line - 1) : table.At(line - 1, at);
    }
}
