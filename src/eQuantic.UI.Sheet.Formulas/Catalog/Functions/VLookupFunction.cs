using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>VLOOKUP</c>: the value in the column named, on the row where the first column holds the value searched for
/// (<see cref="FormulaTableLookup"/>).</summary>
internal static class VLookupFunction
{
    public static FormulaFunction Create() =>
        new("VLOOKUP", [new FormulaParameter("lookup_value"),
            new FormulaParameter("table_array", Reading: FormulaReading.Values), new FormulaParameter("col_index_num"),
            new FormulaParameter("range_lookup", Optional: true)], new FormulaTableLookup(down: true).Evaluate,
            FormulaCategory.Lookup)
        {
            LocalName = () => FormulaNames.VLOOKUP,
        };
}
