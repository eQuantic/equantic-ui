namespace eQuantic.UI.Sheet.Formulas;

/// <summary>A cell the formula reads, <c>A1</c>, with each axis anchored or relative on its own (<c>$A1</c>, <c>A$1</c>,
/// <c>$A$1</c>). Zero-based, as <see cref="CellRef"/>.</summary>
internal sealed class FormulaCell : FormulaNode
{
    /// <summary>The last row Excel addresses.</summary>
    public const int MaxRows = 1_048_576;

    public FormulaCell(int row, int col, bool rowAnchored, bool colAnchored)
    {
        Row = row;
        Col = col;
        RowAnchored = rowAnchored;
        ColAnchored = colAnchored;
    }

    public int Row { get; }

    public int Col { get; }

    public bool RowAnchored { get; }

    public bool ColAnchored { get; }

    /// <summary>The cell as Excel writes it: <c>$A$1</c>.</summary>
    public string ToA1() =>
        (ColAnchored ? "$" : "") + CellRef.ColumnName(Col) + (RowAnchored ? "$" : "") + (Row + 1);
}
