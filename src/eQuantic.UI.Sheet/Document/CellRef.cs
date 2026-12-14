namespace eQuantic.UI.Sheet;

/// <summary>
/// A cell address: 0-based row and column. <see cref="Key"/> is the SINGLE integer the document
/// indexes by — a record struct makes a fine C# dictionary key and a useless JavaScript Map key
/// (identity, not value), so the key crosses targets as a number. 16384 columns is Excel's own
/// ceiling, which makes the packing stable and the interop honest. The key is a <see langword="long"/>:
/// packed into an <see langword="int"/> it overflowed at row 131 072 in .NET and not in the browser,
/// where every number is a double, so the two targets disagreed long before Excel's 1 048 576 rows.
/// </summary>
public readonly record struct CellRef(int Row, int Col) : IComparable<CellRef>
{
    public const int MaxCols = 16384;

    /// <summary>The last row of Excel's grid is this one less: 1 048 576 rows, as a formula can address them.</summary>
    internal const int MaxRows = 1_048_576;

    public long Key => (long)Row * MaxCols + Col;

    public static CellRef FromKey(long key) => new((int)(key / MaxCols), (int)(key % MaxCols));

    public int CompareTo(CellRef other) =>
        Row != other.Row ? Row.CompareTo(other.Row) : Col.CompareTo(other.Col);

    /// <summary>"A1" for (0,0) — the spelling every spreadsheet user already reads.</summary>
    public string ToA1() => ColumnName(Col) + (Row + 1);

    /// <summary>A column's name the way every spreadsheet spells it: A to Z, then AA, AB, and on to
    /// XFD, the last of Excel's.</summary>
    public static string ColumnName(int col)
    {
        var name = "";
        while (true)
        {
            name = (char)('A' + col % 26) + name;
            col = col / 26 - 1;
            if (col < 0) break;
        }
        return name;
    }

    /// <summary>Parses "B12" back to (11, 1). Null for anything that is not an A1 address.</summary>
    public static CellRef? ParseA1(string text)
    {
        if (string.IsNullOrEmpty(text)) return null;
        var col = 0;
        var i = 0;
        while (i < text.Length && text[i] >= 'A' && text[i] <= 'Z')
        {
            col = col * 26 + (text[i] - 'A' + 1);
            i++;
        }
        if (i == 0 || i == text.Length) return null;
        var row = 0;
        while (i < text.Length)
        {
            if (text[i] < '0' || text[i] > '9') return null;
            row = row * 10 + (text[i] - '0');
            i++;
        }
        if (row == 0) return null;
        return new CellRef(row - 1, col - 1);
    }
}
