using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// The ranges whose held cells a step has read (#989). A cell is settled before anything reads it and does not change
/// again in the step, so what one formula read is what the next one reads. It lives as long as its step, and past a
/// million cells kept it keeps no more.
/// </summary>
internal sealed class FormulaRangeCache
{
    private const int Limit = 1_000_000;

    private readonly Dictionary<string, FormulaCells> _ranges = new();
    private int _kept;

    public FormulaCells? Find(SheetRange area) => _ranges.TryGetValue(Key(area), out var cells) ? cells : null;

    public void Keep(FormulaCells cells)
    {
        if (_kept + cells.Held.Count > Limit) return;
        _kept += cells.Held.Count;
        _ranges[Key(cells.Area)] = cells;
    }

    private static string Key(SheetRange area) => $"{area.TopRow},{area.LeftCol},{area.BottomRow},{area.RightCol}";
}
