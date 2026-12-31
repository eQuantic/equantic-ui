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

    public Grid(IReadOnlyList<GridTrack> columns, Space gap = default, Space? rowGap = null,
        SizeValue width = default, SizeValue height = default, EdgeInsets? padding = null)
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
        Width = width;
        Height = height;
        Padding = padding ?? default;
    }

    public IReadOnlyList<GridTrack> Columns { get; }

    /// <summary>Gap between COLUMNS. <see cref="RowGap"/> defaults to it.</summary>
    public Space Gap { get; }
    public Space? RowGap { get; }
    public EdgeInsets Padding { get; }
    public SizeValue Width { get; }
    public SizeValue Height { get; }

    public IReadOnlyList<VisualNode> Children => _children;
    public void Add(VisualNode child) => _children.Add(child);
    public IEnumerator<VisualNode> GetEnumerator() => _children.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => _children.GetEnumerator();

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
