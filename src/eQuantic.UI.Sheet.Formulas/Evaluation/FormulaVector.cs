using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// One row or one column a lookup searches (#989), from cells or from an array: the places that hold something, in order.
/// The empty ones between and after them are known by their absence (<see cref="Empty"/>), so a whole column costs what it
/// holds.
/// </summary>
internal sealed class FormulaVector
{
    private readonly List<FormulaPlace> _places;

    /// <summary>How many places the row or the column has, the empty ones too.</summary>
    private readonly int _length;

    private FormulaVector(List<FormulaPlace> places, int length)
    {
        _places = places;
        _length = length;
    }

    public int Count => _places.Count;

    /// <summary>The place at <paramref name="index"/> among those that hold something.</summary>
    public FormulaPlace Place(int index) => _places[index];

    /// <summary>The first place that holds nothing, or the last one where <paramref name="fromEnd"/>, counted from 0; -1
    /// where each holds something.</summary>
    public int Empty(bool fromEnd)
    {
        var at = fromEnd ? _length - 1 : 0;
        for (var n = 0; n < _places.Count; n++)
        {
            var place = _places[fromEnd ? _places.Count - 1 - n : n];
            if (at < place.At || at > place.Until) break;
            at = fromEnd ? place.At - 1 : place.Until + 1;
        }
        return at < _length ? at : -1;
    }

    /// <summary>The held cells of one row or one column of a sheet.</summary>
    public static FormulaVector OfCells(FormulaCells cells)
    {
        var places = new List<FormulaPlace>();
        var across = cells.Rows == 1;
        foreach (var held in cells.Held)
        {
            var at = across ? held.Col : held.Row;
            places.Add(new FormulaPlace(at, at, held.Value));
        }
        return new FormulaVector(places, across ? cells.Cols : cells.Rows);
    }

    /// <summary>The places of one row or one column of an array that hold something.</summary>
    public static FormulaVector OfArray(FormulaArray array)
    {
        var places = new List<FormulaPlace>();
        var across = array.Rows.Length == 1;
        var axis = across ? array.Cols : array.Rows;
        for (var i = 0; i < axis.Stored; i++)
        {
            var value = across ? array.At(0, i) : array.At(i, 0);
            if (value.Kind == SheetValueKind.Empty) continue;
            places.Add(new FormulaPlace(i, i == axis.Stored - 1 ? axis.Length - 1 : i, value));
        }
        return new FormulaVector(places, axis.Length);
    }
}
