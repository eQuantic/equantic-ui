using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// The ways Excel's lookups search a row or a column (#989). A number is equal to one that holds the same bits, so
/// <c>0.1+0.2</c> does not find <c>0.3</c>, though <c>=</c> says they are equal, and texts are equal without regard to
/// case. An exact search takes the first place that is equal. A search of sorted values halves them, looking only at those
/// of the kind searched for, as Excel does: it answers what a sorted list holds, and over an unsorted one whatever the
/// halving reaches. Every answer is a place counted from 0, or -1.
/// </summary>
internal sealed class FormulaSearch
{
    private readonly FormulaVector _vector;
    private readonly FormulaCoercion _values;

    public FormulaSearch(FormulaVector vector, FormulaCoercion values)
    {
        _vector = vector;
        _values = values;
    }

    /// <summary>The first place equal to <paramref name="lookup"/>, or the last one where <paramref name="fromEnd"/>. With
    /// <paramref name="wildcards"/>, a text holding <c>*</c>, <c>?</c> or <c>~</c> is a <see cref="FormulaPattern"/> the
    /// texts are matched with.</summary>
    public int Exact(SheetValue lookup, bool wildcards, bool fromEnd)
    {
        var pattern = wildcards && lookup.Kind == SheetValueKind.Text && (FormulaPattern.IsWritten(lookup.Text) || lookup.Text.Contains('~'))
            ? new FormulaPattern(lookup.Text)
            : null;
        for (var n = 0; n < _vector.Count; n++)
        {
            var place = _vector.Place(fromEnd ? _vector.Count - 1 - n : n);
            var equal = pattern is null
                ? Equal(place.Value, lookup)
                : place.Value.Kind == SheetValueKind.Text && pattern.Matches(place.Value.Text);
            if (equal) return fromEnd ? place.Until : place.At;
        }
        return -1;
    }

    /// <summary>In values sorted upwards, the last place not above <paramref name="lookup"/>, as <c>MATCH</c> with 1 and
    /// an approximate <c>VLOOKUP</c> answer: the halving stops at the first equal value it meets, and the last of the equal
    /// ones beside it is the answer.</summary>
    public int Ascending(SheetValue lookup)
    {
        var low = 0;
        var high = _vector.Count - 1;
        var found = -1;
        while (low <= high)
        {
            var middle = low + (high - low) / 2;
            var at = OfKind(lookup, middle, high);
            var order = at < 0 ? 1 : _values.Order(_vector.Place(at).Value, lookup);
            if (order == 0)
            {
                while (at + 1 < _vector.Count && Equal(_vector.Place(at + 1).Value, lookup)) at++;
                return _vector.Place(at).Until;
            }
            if (order < 0)
            {
                found = at;
                low = at + 1;
            }
            else high = middle - 1;
        }
        return found < 0 ? -1 : _vector.Place(found).Until;
    }

    /// <summary>In values sorted downwards, the first place equal to <paramref name="lookup"/>, or else the last before the
    /// first value below it, as <c>MATCH</c> with -1 answers, one place after another.</summary>
    public int Descending(SheetValue lookup)
    {
        var above = -1;
        for (var i = 0; i < _vector.Count; i++)
        {
            var place = _vector.Place(i);
            if (!SameKind(place.Value, lookup)) continue;
            var order = _values.Order(place.Value, lookup);
            if (order == 0) return place.At;
            if (order < 0) break;
            above = place.Until;
        }
        return above;
    }

    /// <summary>
    /// <c>XMATCH</c>'s and <c>XLOOKUP</c>'s search: <paramref name="mode"/> 0 an exact value, -1 the next smaller where
    /// there is none, 1 the next larger, 2 wildcards; <paramref name="order"/> 1 from the first, -1 from the last, 2
    /// halving values sorted upwards, -2 halving values sorted downwards. An empty cell looked for finds an empty one, where
    /// <c>MATCH</c> looks for 0.
    /// </summary>
    public int Find(SheetValue lookup, int mode, int order)
    {
        if (lookup.Kind == SheetValueKind.Empty)
        {
            var empty = _vector.Empty(order < 0);
            return empty >= 0 || mode != -1 ? empty : Nearest(lookup, mode, order < 0);
        }
        if (order == 2 || order == -2) return Halved(lookup, mode, order == 2);
        var found = Exact(lookup, mode == 2, order == -1);
        if (found >= 0 || mode == 0 || mode == 2) return found;
        return Nearest(lookup, mode, order == -1);
    }

    /// <summary>Whether a match mode and a search order are ones <see cref="Find"/> takes: wildcards are matched one place
    /// after another, so they halve nothing.</summary>
    public static bool Reads(int mode, int order) =>
        mode >= -1 && mode <= 2 && order != 0 && order >= -2 && order <= 2 && !(mode == 2 && Math.Abs(order) == 2);

    /// <summary>The largest value below <paramref name="lookup"/> for -1, the smallest above it for 1, wherever it stands,
    /// the first met of the equals. A text is above every number, a boolean above every text, an error above them, and an
    /// empty cell above all (<see cref="FormulaCoercion.Order"/>).</summary>
    private int Nearest(SheetValue lookup, int mode, bool fromEnd)
    {
        var best = -1;
        for (var n = 0; n < _vector.Count; n++)
        {
            var i = fromEnd ? _vector.Count - 1 - n : n;
            var value = _vector.Place(i).Value;
            if (_values.Order(value, lookup) * mode <= 0) continue;
            if (best < 0 || _values.Order(value, _vector.Place(best).Value) * mode < 0) best = i;
        }
        if (best < 0) return mode == 1 ? _vector.Empty(fromEnd) : -1;
        return fromEnd ? _vector.Place(best).Until : _vector.Place(best).At;
    }

    /// <summary>The search by halving, which finds the first of the equal values sorted upwards and the last of them sorted
    /// downwards.</summary>
    private int Halved(SheetValue lookup, int mode, bool upwards)
    {
        var before = upwards ? Before(lookup, true, false) : Before(lookup, false, true);
        var equal = upwards ? Next(before, lookup) : before;
        if (equal >= 0 && Equal(_vector.Place(equal).Value, lookup)) return upwards ? _vector.Place(equal).At : _vector.Place(equal).Until;
        if (mode == 0) return -1;
        // What halving stopped at is on one side of the value, and the next of its kind on the other.
        var i = mode < 0 == upwards ? before : Next(before, lookup);
        return i < 0 ? -1 : _vector.Place(i).At;
    }

    /// <summary>The last index whose value of the lookup's kind is below it, or above it where the values are not sorted
    /// <paramref name="upwards"/>, or equal to it with <paramref name="orEqual"/>; -1 when none is.</summary>
    private int Before(SheetValue lookup, bool upwards, bool orEqual)
    {
        var low = 0;
        var high = _vector.Count - 1;
        var found = -1;
        while (low <= high)
        {
            var middle = low + (high - low) / 2;
            var at = OfKind(lookup, middle, high);
            var order = at < 0 ? 0 : _values.Order(_vector.Place(at).Value, lookup);
            if (at >= 0 && ((upwards ? order < 0 : order > 0) || (orEqual && order == 0)))
            {
                found = at;
                low = at + 1;
            }
            else high = middle - 1;
        }
        return found;
    }

    /// <summary>The next index after <paramref name="index"/> whose value is of the lookup's kind, or -1.</summary>
    private int Next(int index, SheetValue lookup) => OfKind(lookup, index + 1, _vector.Count - 1);

    /// <summary>The first index from <paramref name="from"/> to <paramref name="to"/> whose value is of the lookup's kind, or
    /// -1.</summary>
    private int OfKind(SheetValue lookup, int from, int to)
    {
        for (var i = from; i <= to; i++)
            if (SameKind(_vector.Place(i).Value, lookup))
                return i;
        return -1;
    }

    private bool Equal(SheetValue value, SheetValue lookup) =>
        lookup.IsNumeric
            ? value.IsNumeric && value.Number == lookup.Number
            : value.Kind == lookup.Kind && _values.Order(value, lookup) == 0;

    /// <summary>Whether two values are both numbers (a date is one), both texts or both booleans.</summary>
    private static bool SameKind(SheetValue value, SheetValue lookup) =>
        lookup.IsNumeric ? value.IsNumeric : value.Kind == lookup.Kind;
}
