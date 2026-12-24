using System;
using System.Collections.Generic;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// What a <see cref="CustomScrollView"/> remembers of the boxes its slivers measure (#2067): by the box's place, the
/// extent it last reported and the constraints it was last laid out with. The view keeps it across its builds, where the
/// slivers are made again by every one.
/// <para>
/// A place is the path of the groups around the box, then in its own parent the key of the box, or its index when it has
/// none. It is how the engine matches the children of a column, so a measurement, the position that reports it and what
/// the box holds move together.
/// </para>
/// </summary>
internal sealed class SliverExtents
{
    private readonly Dictionary<string, float> _extents = new();
    private readonly Dictionary<string, SliverConstraints> _stood = new();
    private readonly Dictionary<string, int> _keys = new();
    private readonly HashSet<string> _asked = new();
    private readonly HashSet<string> _measured = new();
    private readonly Action<string, float> _report;

    /// <param name="report">Told the place of a box and the extent it was laid out at.</param>
    public SliverExtents(Action<string, float> report)
    {
        _report = report;
    }

    /// <summary>A build starts: no place has been asked for, measured or claimed by a key yet.</summary>
    public void BeginBuild()
    {
        _asked.Clear();
        _measured.Clear();
        _keys.Clear();
    }

    /// <summary>A build ends: what no sliver asked for in it stands nowhere, and is forgotten.</summary>
    public void EndBuild()
    {
        var gone = new List<string>();
        foreach (var place in _stood.Keys)
            if (!_asked.Contains(place)) gone.Add(place);
        foreach (var place in gone)
        {
            _stood.Remove(place);
            _extents.Remove(place);
        }
    }

    /// <summary>The place of the sliver at <paramref name="index"/> of what stands at <paramref name="parent"/>: by its
    /// key, unless a sliver before it took that key in this build, and then by its index, so two never share a number.
    /// </summary>
    public string PlaceOf(string parent, int index, string? key)
    {
        if (key is null) return parent + "/" + index;
        var keyed = parent + "#" + key;
        if (!_keys.ContainsKey(keyed)) _keys[keyed] = index;
        return _keys[keyed] == index ? keyed : parent + "/" + index;
    }

    /// <summary>The extent last reported for the box at <paramref name="place"/>, 0 when it never was, recording that it
    /// now stands where <paramref name="constraints"/> say.</summary>
    public float Ask(string place, SliverConstraints constraints)
    {
        _asked.Add(place);
        _stood[place] = constraints;
        return ExtentAt(place);
    }

    /// <summary>The extent last reported for the box at <paramref name="place"/>, 0 when it never was.</summary>
    public float ExtentAt(string place) => _extents.ContainsKey(place) ? _extents[place] : 0;

    /// <summary>Where the box at <paramref name="place"/> stood when it was last laid out, or null when no sliver asked
    /// for it.</summary>
    public SliverConstraints? StoodAt(string place) => _stood.ContainsKey(place) ? _stood[place] : null;

    /// <summary>Keeps the extent the box at <paramref name="place"/> reported, to the last fraction.</summary>
    public void Keep(string place, float extent)
    {
        _extents[place] = extent;
    }

    /// <summary>The node that measures <paramref name="child"/> for <paramref name="place"/>, keyed as the child is, or by
    /// the place when it has no key: a node tells a size once, so another box of the same height standing where this one
    /// stood, at a place of its own, has to be another node to be told at all.</summary>
    /// <exception cref="InvalidOperationException">A second box at the same place in one build.</exception>
    public VisualNode Measure(string place, VisualNode child)
    {
        if (_measured.Contains(place))
            throw new InvalidOperationException(
                "Two boxes were measured at one place in one build, and would share one number. A sliver that holds more "
                + "than one gives each its own context, context.At(index, sliver) (SliverContext.At), to Layout and to "
                + "Build.");
        _measured.Add(place);
        var report = _report;
        return new Measured(child, size => report(place, size.Height)) { Key = KeyOf(child) ?? place };
    }

    /// <summary>The key a box is matched by, null when it has none: an empty one matches nothing, as in any column.
    /// </summary>
    public static string? KeyOf(VisualNode child) => child.Key is { Length: > 0 } key ? key : null;
}
