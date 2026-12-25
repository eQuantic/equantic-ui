using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>A walk over the held cells of a range, asked for places in reading order (#989): what stands at a place is
/// found by going on from the one asked before, so walking several ranges side by side costs what they hold.</summary>
internal sealed class FormulaCursor
{
    private readonly List<FormulaHeld> _held;
    private int _next;

    public FormulaCursor(FormulaCells cells) => _held = cells.Held;

    /// <summary>The value at a place, empty where nothing is held. No place before one already asked for is asked.</summary>
    public SheetValue At(int row, int col)
    {
        while (_next < _held.Count && (_held[_next].Row < row || (_held[_next].Row == row && _held[_next].Col < col)))
            _next++;
        if (_next < _held.Count && _held[_next].Row == row && _held[_next].Col == col) return _held[_next].Value;
        return SheetValue.Empty;
    }

    /// <summary>The first held cell at or after a place, null past the last.</summary>
    public FormulaHeld? From(int row, int col)
    {
        At(row, col);
        if (_next < _held.Count) return _held[_next];
        return null;
    }
}
