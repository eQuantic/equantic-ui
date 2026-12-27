using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>HLOOKUP</c>: the value in the row named, on the column where the first row holds the value searched for
/// (<see cref="FormulaTableLookup"/>).</summary>
internal static class HLookupFunction
{
    public static FormulaFunction Create() =>
        new("HLOOKUP", [new FormulaParameter("lookup_value"),
            new FormulaParameter("table_array", Reading: FormulaReading.Values), new FormulaParameter("row_index_num"),
            new FormulaParameter("range_lookup", Optional: true)], new FormulaTableLookup(down: false).Evaluate,
            FormulaCategory.Lookup)
        {
            LocalName = () => FormulaNames.HLOOKUP,
        };
}
