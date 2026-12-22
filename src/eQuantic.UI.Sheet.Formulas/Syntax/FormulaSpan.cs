namespace eQuantic.UI.Sheet.Formulas;

/// <summary>What a range names (#989): the cells between two corners, whole columns (<c>A:C</c>) or whole rows
/// (<c>1:3</c>), which are written without their other axis.</summary>
internal enum FormulaSpan
{
    Cells,
    Columns,
    Rows,
}
