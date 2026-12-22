namespace eQuantic.UI.Sheet.Formulas;

/// <summary>The lookups and references of the fourth tier (#989). Like <see cref="FormulaTierOne"/> it builds the list
/// and nothing else.</summary>
internal static class FormulaTierFour
{
    public static List<FormulaFunction> Functions() =>
    [
        VLookupFunction.Create(),
        HLookupFunction.Create(),
        XLookupFunction.Create(),
        MatchFunction.Create(),
        XMatchFunction.Create(),
        IndexFunction.Create(),
        ChooseFunction.Create(),
        RowFunction.Create(),
        ColumnFunction.Create(),
        RowsFunction.Create(),
        ColumnsFunction.Create(),
        OffsetFunction.Create(),
        IndirectFunction.Create(),
    ];
}
