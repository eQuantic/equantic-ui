namespace eQuantic.UI.Primitives;

/// <summary>
/// Children laid out by a delegate the app writes in C#: Flutter's <c>CustomMultiChildLayout</c>. The
/// <see cref="Delegate"/> measures each child, known by its <see cref="LayoutId"/>, with the constraints it chooses
/// and places it, for a layout the other nodes do not have: a masonry grid, a radial menu.
/// <para>
/// The node takes its room as a <see cref="Box"/> that fills both axes, as <see cref="LayoutBuilder"/> does: the
/// delegate is told the size the parent decides on each axis it decides, and an unbounded maximum where the size is
/// left to what the node holds. The node is the room's size on an axis the parent decides and the delegate's on an
/// axis sized by content.
/// </para>
/// <para>
/// Photon runs the delegate in its layout pass. The browser runs it right after its own layout: the server writes
/// the children, hidden until the browser places them, and the browser lays them out again when the room or a
/// child's size changes. A reader reaches the children in their order here, wherever the delegate places them.
/// </para>
/// </summary>
public sealed class CustomMultiChildLayout : VisualNode
{
    private readonly List<LayoutId> _children = [];

    /// <param name="layoutDelegate">How the children are sized and placed.</param>
    public CustomMultiChildLayout(MultiChildLayoutDelegate layoutDelegate)
    {
        ArgumentNullException.ThrowIfNull(layoutDelegate);
        Delegate = layoutDelegate;
    }

    public sealed override string NodeKind => "customMultiChildLayout";

    /// <summary>How the children are sized and placed.</summary>
    public MultiChildLayoutDelegate Delegate { get; }

    /// <summary>The children, in reading order, each known to the delegate by its id.</summary>
    public IReadOnlyList<LayoutId> Children => _children;

    /// <summary>
    /// Adds a child, which is a <see cref="LayoutId"/>: the delegate knows each child by the id it carries, as
    /// Flutter's knows each by its <c>LayoutId</c>, so a child of another kind, or a second child with an id one
    /// already carries, is refused.
    /// </summary>
    public void Add(VisualNode child)
    {
        ArgumentNullException.ThrowIfNull(child);
        if (child is not LayoutId laidOut)
            throw new ArgumentException(
                $"A child of a CustomMultiChildLayout is a LayoutId, and this one is a {child.NodeKind}: the delegate knows each child by the id it carries.",
                nameof(child));
        foreach (var known in _children)
            if (Equals(known.Id, laidOut.Id))
                throw new ArgumentException(
                    $"Two children of a CustomMultiChildLayout carry the id '{laidOut.Id}': a delegate knows each child by one id.",
                    nameof(child));
        _children.Add(laidOut);
    }

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
