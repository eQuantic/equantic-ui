namespace eQuantic.UI.Primitives;

/// <summary>
/// An area a <see cref="DragItem"/> is carried over and dropped on, wherever in it the person lets go (#2117): a
/// week's grid, or one day's column of it. The child is the area as it is laid out, a <c>Stack</c> holding its blocks
/// in <c>Positioned</c>s, say: the node marks it and adds no box. An item belongs to the nearest zone above it, and is
/// carried to the zones of that zone's <see cref="Group"/>.
/// <para>
/// The place is the APP's. A drop is reported, never applied: <see cref="OnDropped"/> hands over a
/// <see cref="ZoneDrop"/>, the item, the zone it left, the zone it lands in and where in it, and the app moves the
/// event in its own data and builds again, as a <see cref="Sortable"/> leaves its list to the app. While an item is
/// carried over the zone, <see cref="OnHovered"/> reports where it would land, so the app paints the place, and
/// <see cref="Accepts"/> is asked before a place is offered, so an app can refuse a closed day.
/// </para>
/// <para>
/// A place is measured in the zone's own coordinates, from its top and from its reading start, and snapped to the
/// zone's <see cref="Step"/>: the keyboard moves an item by those steps too. A mouse picks an item up past a few pixels
/// and a finger after holding it still, a copy of it follows the pointer and the item is dimmed in its place, as the
/// theme's <see cref="IAppTheme.Sortable"/> look says, and the scroller under the pointer scrolls near its edge.
/// </para>
/// <para>
/// A pointer's item lands on what a press there would reach (#2834), as in Flutter: a bar, a panel or a block that stands
/// over the zone without being part of it keeps the item from it, and what the zone holds does not. So an app that paints
/// where the item would land paints it INSIDE the zone.
/// </para>
/// </summary>
public sealed class DropZone : SingleChildNode
{
    public override string NodeKind => "dropZone";

    public DropZone(VisualNode child, string id, Action<ZoneDrop> onDropped, ZoneAnnouncements? announcements = null)
        : base(child)
    {
        Id = id;
        OnDropped = onDropped;
        Announcements = announcements;
    }

    /// <summary>The zone's name in what it reports, <see cref="ZoneDrop.From"/> and <see cref="ZoneDrop.To"/>: a day,
    /// say. Unique among the zones of its group.</summary>
    public string Id { get; init; }

    /// <summary>An item dropped here, in this zone's coordinates. Never called for a place <see cref="Accepts"/>
    /// refused.</summary>
    public Action<ZoneDrop> OnDropped { get; init; }

    /// <summary>What a reader hears while an item of this zone is carried by the keyboard: how to, and each step, on
    /// every target, in the words of the zone the item was picked up from. <c>UI.DropZone</c> gives the SDK's in the
    /// reader's culture unless the app gives its own; null says nothing, since no realizer has words of its own to
    /// fall back on.</summary>
    public ZoneAnnouncements? Announcements { get; init; }

    /// <summary>The zones that take each other's items share it: a week's days. Empty, the default, is a group of its
    /// own: the zone takes only what it holds.</summary>
    public string Group { get; init; } = "";

    /// <summary>
    /// The app's steps, in logical pixels: <see cref="Size.Width"/> across, toward the reading end, and
    /// <see cref="Size.Height"/> down. A place is snapped to them on each axis whose step is above 0, from the zone's
    /// top and reading start, so a report is made each time the snapped place changes and not on every pixel; on an
    /// axis whose step is 0 a place is a whole pixel. A step the pointer carries the item past the zone's edge is a place
    /// too, with the item held at the edge. The keyboard's arrows move a carried item one step, and on an
    /// axis whose step is 0, or past the zone's edge, to the nearest zone of its group that way: a week of one zone a
    /// day steps its days with the cross arrows and its half hours with the others.
    /// </summary>
    public Size Step { get; init; }

    /// <summary>Where a carried item would land while it is over this zone, each time that changes, and <c>null</c>
    /// once it leaves or the carry ends. An item held at the zone's edge is reported again for each <see cref="Step"/> the
    /// pointer carries it on, with the same <see cref="ZoneDrop.Position"/> and the pointer's own place in
    /// <see cref="ZoneDrop.Pointer"/> (#2832), so a zone of several columns reads the last one as it reads the others.
    /// Opt-in, because each report builds the component again.</summary>
    public Action<ZoneDrop?>? OnHovered { get; init; }

    /// <summary>The app's guard, asked before a place is offered: a place it refuses is neither reported nor dropped
    /// on. Null takes every place.</summary>
    public Func<ZoneDrop, bool>? Accepts { get; init; }

    /// <summary>The app's words for a place, which a reader hears while the keyboard carries an item ("Tuesday,
    /// 10:30"): the <c>{1}</c> of each step's words. Null names the place by the zone's <see cref="Label"/>.</summary>
    public Func<ZoneDrop, string>? Describes { get; init; }

    /// <summary>The zone's name to a reader: a labelled group on every target, and the place's name in what is said
    /// while an item is carried by the keyboard when the zone does not <see cref="Describes"/> its places. Empty, the
    /// zone is no group of its own, and the keyboard names it by its <see cref="Id"/>.</summary>
    public string Label { get; init; } = "";

    /// <summary>Whether the zone takes items at all. A disabled zone neither starts nor takes a carry.</summary>
    public bool Enabled { get; init; } = true;

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
