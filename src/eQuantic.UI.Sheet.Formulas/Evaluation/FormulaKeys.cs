using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// What <c>MATCH</c>, <c>XMATCH</c> and <c>XLOOKUP</c> begin with (#989): the value their first argument is, and the one row
/// or one column their second is, which they search for it.
/// </summary>
internal sealed class FormulaKeys
{
    private readonly FormulaArguments _args;

    private FormulaKeys(FormulaArguments args, SheetValue lookup, FormulaTable table)
    {
        _args = args;
        Lookup = lookup;
        Table = table;
    }

    /// <summary>The value looked for.</summary>
    public SheetValue Lookup { get; }

    /// <summary>The keys, as the table they are.</summary>
    public FormulaTable Table { get; }

    /// <summary>Whether the keys are one row or one column, which is all these functions search.</summary>
    public bool IsLine => Table.Rows == 1 || Table.Cols == 1;

    /// <summary>What is answered where no key is found.</summary>
    public static SheetValue Missing => SheetValue.FromError(SheetError.NotAvailable);

    /// <summary>The keys of a call that looks for <paramref name="lookup"/>, or null with <paramref name="error"/>, the
    /// answer, where the value looked for or the keys are an error: an error is found nowhere, not even among errors.</summary>
    public static FormulaKeys? Of(FormulaArguments args, SheetValue lookup, out SheetValue error)
    {
        if (lookup.Kind == SheetValueKind.Error)
        {
            error = lookup;
            return null;
        }
        var table = FormulaTable.Of(args, 1, out error);
        return table is null ? null : new FormulaKeys(args, lookup, table);
    }

    public FormulaSearch Search() => new(Table.Vector(), _args.Coercion);

    /// <summary>The place the match mode at <paramref name="option"/> and the search mode after it find, -1 for none, or
    /// <c>#VALUE!</c> for a mode there is not and for keys that are no line.</summary>
    public SheetError Find(int option, out int at)
    {
        at = -1;
        var mode = _args.Option(option, 0);
        var order = _args.Option(option + 1, 1);
        if (_args.Error != SheetError.None) return _args.Error;
        if (!FormulaSearch.Reads(mode, order) || !IsLine) return SheetError.Value;
        at = Search().Find(Lookup, mode, order);
        return SheetError.None;
    }

    /// <summary>A place as <c>MATCH</c> and <c>XMATCH</c> answer it, counted from 1.</summary>
    public static SheetValue Position(int at) => at < 0 ? Missing : SheetValue.FromNumber(at + 1);
}
