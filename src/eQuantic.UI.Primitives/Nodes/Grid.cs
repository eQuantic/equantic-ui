using System.Collections;

namespace eQuantic.UI.Primitives;

/// <summary>
/// TRUE 2D layout (spec S4 — the CSS Grid twin, v1 auto-flow): explicit column tracks, children
/// placed left→right wrapping to new rows, per-child <see cref="VisualNode.GridSpan"/>. Rows size to
/// their tallest cell. Realized as CSS Grid on the web and a track-sizing pass on Photon.
/// </summary>
public sealed class Grid : VisualNode, IEnumerable<VisualNode>
{
    private readonly List<VisualNode> _children = new();

    public override string NodeKind => "grid";

    public Grid(IReadOnlyList<GridTrack> columns, float gap = 0, float? rowGap = null,
        CrossAlign cross = CrossAlign.Stretch)
    {
        // An auto-fill track decides the column count from the width; beside another track it would
        // need a solver to share the width with it, and no handoff asks for that.
        if (columns.Count > 1 && columns.Any(c => c.Repeats))
            throw new ArgumentException(
                "An auto-fill track (GridTrack.AutoFill) is the grid's whole column list; it cannot stand beside another track.",
                nameof(columns));
        Columns = columns;
        Gap = gap;
        RowGap = rowGap;
        Cross = cross;
    }

    public IReadOnlyList<GridTrack> Columns { get; }

    /// <summary>Gap between COLUMNS. <see cref="RowGap"/> defaults to it.</summary>
    public float Gap { get; init; }
    public float? RowGap { get; init; }

    /// <summary>Where an item shorter than its row stands in it: at the row's top, in its middle or at its foot, for every row of
    /// the grid by that row's own height.</summary>
    public CrossAlign Cross { get; init; }

    public EdgeInsets Padding { get; init; }
    public SizeValue Width { get; init; }
    public SizeValue Height { get; init; }

    public IReadOnlyList<VisualNode> Children => _children;
    public void Add(VisualNode child) => _children.Add(child);
    public IEnumerator<VisualNode> GetEnumerator() => _children.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => _children.GetEnumerator();

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
