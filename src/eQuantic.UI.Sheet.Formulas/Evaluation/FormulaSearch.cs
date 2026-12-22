using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// The ways Excel's lookups search a row or a column (#989). An exact search takes the first place that is equal, texts
/// without regard to case and numbers equal in fifteen digits, a value never equal to one of another kind. A search of
/// sorted values halves them, looking only at those of the kind searched for, as Excel does: it answers what a sorted list
/// holds, and over an unsorted one whatever the halving reaches. Every answer is a place counted from 0, or -1.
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

    /// <summary>The first place equal to <paramref name="lookup"/>, or the last one where <paramref name="fromEnd"/>. An
    /// error is equal to the same error. With <paramref name="wildcards"/>, a text holding <c>*</c>, <c>?</c> or <c>~</c>
    /// is a <see cref="FormulaPattern"/> the texts are matched with.</summary>
    public int Exact(SheetValue lookup, bool wildcards, bool fromEnd)
    {
        var pattern = wildcards && lookup.Kind == SheetValueKind.Text && IsPattern(lookup.Text)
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
    /// an approximate <c>VLOOKUP</c> answer.</summary>
    public int Ascending(SheetValue lookup)
    {
        var i = Last(lookup, upTo: true, orEqual: true);
        return i < 0 ? -1 : _vector.Place(i).Until;
    }

    /// <summary>In values sorted downwards, the smallest not below <paramref name="lookup"/>, the first of the ones equal
    /// to it, as <c>MATCH</c> with -1 answers.</summary>
    public int Descending(SheetValue lookup)
    {
        var above = Last(lookup, upTo: false, orEqual: false);
        var next = Next(above, lookup);
        if (next >= 0 && Equal(_vector.Place(next).Value, lookup)) return _vector.Place(next).At;
        return above < 0 ? -1 : _vector.Place(above).At;
    }

    /// <summary>
    /// <c>XMATCH</c>'s and <c>XLOOKUP</c>'s search: <paramref name="mode"/> 0 an exact value, -1 the next smaller where
    /// there is none, 1 the next larger, 2 wildcards; <paramref name="order"/> 1 from the first, -1 from the last, 2
    /// halving values sorted upwards, -2 halving values sorted downwards.
    /// </summary>
    public int Find(SheetValue lookup, int mode, int order)
    {
        if (lookup.Kind == SheetValueKind.Error) return Exact(lookup, false, order == -1);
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
    /// the first met of the equals.</summary>
    private int Nearest(SheetValue lookup, int mode, bool fromEnd)
    {
        var best = -1;
        for (var n = 0; n < _vector.Count; n++)
        {
            var i = fromEnd ? _vector.Count - 1 - n : n;
            var value = _vector.Place(i).Value;
            if (!SameKind(value, lookup) || _values.Compare(value, lookup) * mode <= 0) continue;
            if (best < 0 || _values.Compare(value, _vector.Place(best).Value) * mode < 0) best = i;
        }
        if (best < 0) return -1;
        return fromEnd ? _vector.Place(best).Until : _vector.Place(best).At;
    }

    private int Halved(SheetValue lookup, int mode, bool upwards)
    {
        var i = Last(lookup, upTo: upwards, orEqual: true);
        if (i >= 0 && Equal(_vector.Place(i).Value, lookup)) return _vector.Place(i).At;
        if (mode == 0 || mode == 2) return -1;
        // What halving stopped at is on one side of the value, and the next of its kind on the other.
        var before = mode < 0 == upwards;
        if (!before) i = Next(i, lookup);
        return i < 0 ? -1 : _vector.Place(i).At;
    }

    /// <summary>The last index whose value of the lookup's kind is before it, in the direction <paramref name="upTo"/>
    /// says the values are sorted in (below it upwards, above it downwards), or equal to it with
    /// <paramref name="orEqual"/>; -1 when none is.</summary>
    private int Last(SheetValue lookup, bool upTo, bool orEqual)
    {
        var low = 0;
        var high = _vector.Count - 1;
        var found = -1;
        while (low <= high)
        {
            var middle = low + (high - low) / 2;
            var at = middle;
            while (at <= high && !SameKind(_vector.Place(at).Value, lookup)) at++;
            if (at > high)
            {
                high = middle - 1;
                continue;
            }
            var order = _values.Compare(_vector.Place(at).Value, lookup);
            if ((upTo ? order < 0 : order > 0) || (orEqual && order == 0))
            {
                found = at;
                low = at + 1;
            }
            else high = middle - 1;
        }
        return found;
    }

    /// <summary>The next index after <paramref name="index"/> whose value is of the lookup's kind, or -1.</summary>
    private int Next(int index, SheetValue lookup)
    {
        for (var i = index + 1; i < _vector.Count; i++)
            if (SameKind(_vector.Place(i).Value, lookup))
                return i;
        return -1;
    }

    private bool Equal(SheetValue value, SheetValue lookup)
    {
        if (lookup.Kind == SheetValueKind.Error) return value.Kind == SheetValueKind.Error && value.Error == lookup.Error;
        return SameKind(value, lookup) && _values.Compare(value, lookup) == 0;
    }

    /// <summary>Whether two values are both numbers (a date is one), both texts or both booleans.</summary>
    private static bool SameKind(SheetValue value, SheetValue lookup)
    {
        if (lookup.IsNumeric) return value.IsNumeric;
        return value.Kind == lookup.Kind;
    }

    private static bool IsPattern(string text) => text.Contains('*') || text.Contains('?') || text.Contains('~');
}
