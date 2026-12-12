namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// Which formulas read the rectangle a cell lies in (#989). A rectangle up to <see cref="NarrowColumns"/> columns wide is
/// filed under each column it covers and one wider in a list of its own, so a cell looks at the rectangles of its column
/// and the wide ones, whatever the number of rows they cover: <c>A:A</c> is one entry. Keys are the columns, <c>int</c>s.
/// </summary>
internal sealed class FormulaAreaIndex
{
    /// <summary>The widest rectangle filed under its columns.</summary>
    public const int NarrowColumns = 64;

    private readonly Dictionary<int, List<FormulaArea>> _byColumn = new();
    private readonly List<FormulaArea> _wide = new();
    private int _count;

    /// <summary>Whether no rectangle is filed, which is what a walk over a sheet of single cells checks first.</summary>
    public bool IsEmpty => _count == 0;

    public void Add(FormulaArea area)
    {
        _count++;
        var range = area.Range;
        if (range.ColCount > NarrowColumns)
        {
            _wide.Add(area);
            return;
        }
        for (var col = range.LeftCol; col <= range.RightCol; col++)
        {
            if (!_byColumn.TryGetValue(col, out var list))
            {
                list = new List<FormulaArea>();
                _byColumn[col] = list;
            }
            list.Add(area);
        }
    }

    public void Remove(FormulaArea area)
    {
        _count--;
        var range = area.Range;
        if (range.ColCount > NarrowColumns)
        {
            _wide.Remove(area);
            return;
        }
        for (var col = range.LeftCol; col <= range.RightCol; col++)
        {
            if (!_byColumn.TryGetValue(col, out var list)) continue;
            list.Remove(area);
            if (list.Count == 0) _byColumn.Remove(col);
        }
    }

    /// <summary>Adds to <paramref name="into"/> the formula of every rectangle that holds <paramref name="cell"/>.</summary>
    public void Readers(CellRef cell, List<FormulaVertex> into)
    {
        if (_count == 0) return;
        if (_byColumn.TryGetValue(cell.Col, out var list))
        {
            foreach (var area in list)
                if (area.Range.Contains(cell)) into.Add(area.Reader);
        }
        foreach (var area in _wide)
            if (area.Range.Contains(cell)) into.Add(area.Reader);
    }
}
