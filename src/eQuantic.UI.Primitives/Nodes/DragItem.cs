namespace eQuantic.UI.Primitives;

/// <summary>
/// A block a person carries over a <see cref="DropZone"/> and drops wherever in it they let go (#2117): a scheduler's
/// event, picked up by a pointer that means to move it, a mouse past a few pixels of travel or a finger held still a
/// moment. A press that does not travel is a press, so a block that is a link opens it, and the click that ends a carry
/// never reaches it. The child is the block as drawn; the node adds no box. It belongs to the nearest zone above it.
/// <para>
/// The keyboard carries it too: Space picks it up, the arrows move it by its zone's steps, Enter or Space drops it,
/// Escape puts it back, each step said to a reader. A child that takes no focus of its own (a box rather than a
/// button) becomes a Tab stop for that.
/// </para>
/// </summary>
public sealed class DragItem : SingleChildNode
{
    public override string NodeKind => "dragItem";

    public DragItem(VisualNode child, string id, bool enabled = true, string name = "")
        : base(child)
    {
        Id = id;
        Enabled = enabled;
        Name = name;
    }

    /// <summary>The item's name in what its zone reports (<see cref="ZoneDrop.Item"/>): an event's id, say. Unique
    /// among the items of its group. Not the node's <see cref="VisualNode.Key"/>, which is its identity among its
    /// siblings in the tree.</summary>
    public string Id { get; }

    /// <summary>Whether a pointer or the keyboard may pick the item up. A disabled one stays where it is.</summary>
    public bool Enabled { get; }

    /// <summary>The item's name in what is said while the keyboard carries it ("Picked up Dentist, Tuesday, 10:30"),
    /// on every target. Empty, the default, names the item by what its subtree says. Not a label: the item marks its
    /// child and adds no accessible name of its own.</summary>
    public string Name { get; }

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
