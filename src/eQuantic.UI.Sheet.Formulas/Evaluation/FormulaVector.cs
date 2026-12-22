using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// One row or one column a lookup searches (#989), from cells or from an array: the places that hold something, in order.
/// An empty cell is found by no lookup, so it is not one of them, and a whole column costs what it holds.
/// </summary>
internal sealed class FormulaVector
{
    private readonly List<FormulaPlace> _places;

    private FormulaVector(List<FormulaPlace> places) => _places = places;

    public int Count => _places.Count;

    /// <summary>The place at <paramref name="index"/> among those that hold something.</summary>
    public FormulaPlace Place(int index) => _places[index];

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
        return new FormulaVector(places);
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
        return new FormulaVector(places);
    }
}
