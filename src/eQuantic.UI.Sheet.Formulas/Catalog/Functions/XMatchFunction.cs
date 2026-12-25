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
        var keys = FormulaKeys.Of(args, args.Value(0), out var error);
        if (keys is null) return error;
        var refused = keys.Find(2, out var at);
        return refused == SheetError.None ? FormulaKeys.Position(at) : SheetValue.FromError(refused);
    }
}
