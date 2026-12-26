using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// The pairs of a range and its criteria a conditional function is given (#989), all of one shape, met place by place: a
/// place meets them when the cell each range holds there meets its criteria.
/// </summary>
internal sealed class FormulaConditions
{
    private readonly List<FormulaCells> _ranges = new();
    private readonly List<FormulaCriterion> _criteria = new();

    /// <summary>What <c>SUMIF</c> and <c>AVERAGEIF</c> meet: the numbers where the first argument meets the second, taken
    /// from the third, read in the first one's shape from its own first cell, or from the first when there is no
    /// third.</summary>
    public static FormulaTally OfRange(FormulaArguments args)
    {
        var conditions = new FormulaConditions();
        var error = conditions.Add(args, 0, 1);
        if (error != SheetError.None) return FormulaTally.Failed(error);
        var target = conditions.Shape;
        if (args.Count > 2)
        {
            error = args.Area(2, out var from);
            if (error != SheetError.None) return FormulaTally.Failed(error);
            target = FormulaCells.InShapeOf(conditions.Shape, from);
        }
        return new FormulaTally(conditions.Matched(args.Cells(target)));
    }

    /// <summary>What <c>SUMIFS</c> and its family meet: the numbers of the first argument where every pair after it is
    /// met, <c>#VALUE!</c> when it has another shape than theirs.</summary>
    public static FormulaTally OfPairs(FormulaArguments args)
    {
        var conditions = new FormulaConditions();
        var error = conditions.AddPairs(args, 1);
        if (error != SheetError.None) return FormulaTally.Failed(error);
        error = args.Area(0, out var target);
        if (error != SheetError.None) return FormulaTally.Failed(error);
        if (!conditions._ranges[0].SameShape(target)) return FormulaTally.Failed(SheetError.Value);
        return new FormulaTally(conditions.Matched(args.Cells(target)));
    }

    /// <summary>Adds the pair at <paramref name="range"/> and <paramref name="criteria"/>: <c>#VALUE!</c> when the range
    /// is no reference or has another shape than the first, or when the criteria is longer than Excel reads.</summary>
    public SheetError Add(FormulaArguments args, int range, int criteria)
    {
        var value = args.Value(criteria);
        var error = args.Area(range, out var cells);
        if (error != SheetError.None) return error;
        if (_ranges.Count > 0 && !_ranges[0].SameShape(cells)) return SheetError.Value;
        if (value.Kind == SheetValueKind.Text && value.Text.Length > FormulaCriterion.Limit) return SheetError.Value;
        _ranges.Add(args.Cells(cells));
        _criteria.Add(new FormulaCriterion(value, args.Coercion));
        return SheetError.None;
    }

    /// <summary>The first pair's range, whose shape the others have.</summary>
    public SheetRange Shape => _ranges[0].Area;

    /// <summary>Adds the pairs that start at <paramref name="first"/> and go on to the last argument, <c>#VALUE!</c> when
    /// one has no criteria.</summary>
    public SheetError AddPairs(FormulaArguments args, int first)
    {
        if ((args.Count - first) % 2 != 0) return SheetError.Value;
        for (var i = first; i < args.Count; i += 2)
        {
            var error = Add(args, i, i + 1);
            if (error != SheetError.None) return error;
        }
        return SheetError.None;
    }

    /// <summary>The values <paramref name="target"/> holds at the places that meet every criteria, row by row.</summary>
    private List<SheetValue> Matched(FormulaCells target)
    {
        var cursors = Cursors();
        var matched = new List<SheetValue>();
        foreach (var held in target.Held)
            if (Meets(cursors, held.Row, held.Col)) matched.Add(held.Value);
        return matched;
    }

    /// <summary>How many places meet every criteria: the places one of the ranges holds something at, each asked, and the
    /// rest, which are empty in all of them, when every criteria meets an empty cell.</summary>
    public double Count()
    {
        var walks = Cursors();
        var cursors = Cursors();
        var met = 0.0;
        var held = 0.0;
        var row = 0;
        var col = 0;
        while (true)
        {
            FormulaHeld? next = null;
            foreach (var walk in walks)
            {
                if (walk.From(row, col) is not { } cell) continue;
                if (next is not { } first || cell.Row < first.Row || (cell.Row == first.Row && cell.Col < first.Col))
                    next = cell;
            }
            if (next is not { } place) break;
            held++;
            if (Meets(cursors, place.Row, place.Col)) met++;
            row = place.Row;
            col = place.Col + 1;
        }
        foreach (var criterion in _criteria)
            if (!criterion.MeetsEmpty) return met;
        return met + (_ranges[0].Size - held);
    }

    private List<FormulaCursor> Cursors()
    {
        var cursors = new List<FormulaCursor>();
        foreach (var range in _ranges) cursors.Add(new FormulaCursor(range));
        return cursors;
    }

    private bool Meets(List<FormulaCursor> cursors, int row, int col)
    {
        for (var i = 0; i < _criteria.Count; i++)
            if (!_criteria[i].Meets(cursors[i].At(row, col))) return false;
        return true;
    }
}
