using System.Globalization;
using System.Text;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The Photon half of <see cref="Sortable"/> and <see cref="SortableItem"/> (#1537): an item carried inside
/// its list and across the lists of its group, by a pointer and by the keyboard, as the browser's
/// <c>dom/sortable.ts</c> carries it, with the same arithmetic (<see cref="SortPlacement"/>) and the same
/// reports.
/// <para>
/// A mouse or a pen picks an item up past <see cref="SortPlacement.PickUpTravel"/>, so a press that does not
/// travel still presses it, and a finger after holding it still for <see cref="SortPlacement.HoldMs"/>, so a
/// swipe still scrolls the list. The item is dimmed in its place and a copy of it, recorded the first frame it
/// is drawn lifted, is drawn over the frame where the pointer takes it, leaning with the pointer's speed
/// across. Over a list of the same group the place is computed from the items' boxes, offered to the list's
/// guard and reported while it changes; the scroll view under the pointer scrolls near its edge; on release
/// the list it lands in reports the drop. Escape puts it back.
/// </para>
/// <para>
/// In a list whose items have depths (<see cref="Sortable.Indent"/>, #1594) an item carries the deeper items right
/// after it, and a place between two items says the depth the item takes there, from the pointer's travel across or
/// the keyboard's cross arrows, offered to the guard in the order <see cref="SortPlacement.Depths"/> gives.
/// </para>
/// <para>
/// With the focus in an item, Space picks it up: the arrows along its list's axis move it a place, the cross
/// arrows to the neighbouring list of its group (in a list with depths, the depth first while the place offers
/// another), Space or Enter drops it, and Escape, Tab or a press puts it
/// back. Each step is said through the live region of the list the item was picked up from, in that list's
/// <see cref="Sortable.Announcements"/> (#1564). The host never applies a drop: the lists are the app's, and the
/// next build shows where the item went.
/// </para>
/// </summary>
public sealed partial class PhotonHost
{
    /// <summary>The item being carried, or a pointer's candidate to carry.</summary>
    private SortGesture? _sort;

    /// <summary>The id of an item the keyboard just dropped, whose focus follows it to where the app builds it.</summary>
    private string? _sortRefocus;

    // Reused while an item is carried, so a move allocates no lists.
    private readonly List<float> _sortStarts = [];
    private readonly List<float> _sortExtents = [];
    private readonly List<string> _sortIds = [];
    private readonly List<int> _sortDepths = [];
    private readonly List<Element> _sortNested = [];
    private readonly List<SemanticNode> _sortNames = [];

    // ---- the pointer ------------------------------------------------------------------------------------------

    /// <summary>
    /// A press over an item of an enabled list: a candidate a pointer may pick up. A press in a field inside an
    /// item is the field's.
    /// </summary>
    private void PressSort(Point point, PointerKind kind)
    {
        if (_sort is { Press: not null }) return;
        _sort = null;
        if (_lastFrame is not { SortRegions: { Count: > 0 } regions } || OverField(point)) return;
        for (var i = regions.Count - 1; i >= 0; i--)
        {
            if (regions[i].Node is not SortableItem item || !Covers(regions, i, regions[i].Visible, point)) continue;
            var list = ListOf(regions, i);
            if (!item.Enabled || list < 0 || regions[list].Node is not Sortable { Enabled: true } sortable) return;
            _sort = new SortGesture(regions[i].Element, item, regions[list].Element, sortable)
            {
                Press = _press,
                Kind = kind,
                Start = point,
                Pointer = point,
            };
            // A finger's hold is counted from the frame this asks for: a press carries no time of its own.
            if (kind == PointerKind.Touch) NeedsRender = true;
            return;
        }
    }

    /// <summary>A move, which is the sort's once its item is picked up, and picks it up when it travels far
    /// enough under a mouse or a pen. A finger that travels before its hold is scrolling, and the candidate
    /// ends.</summary>
    private bool MoveSort(Point point)
    {
        if (_sort is not { } sort || !ReferenceEquals(sort.Press, _press)) return false;
        if (!sort.Active)
        {
            var travel = MathF.Sqrt((point.X - sort.Start.X) * (point.X - sort.Start.X)
                + (point.Y - sort.Start.Y) * (point.Y - sort.Start.Y));
            if (sort.Kind == PointerKind.Touch)
            {
                if (travel > Touch.PressCancelSlop) _sort = null;
                return false;
            }
            if (travel <= SortPlacement.PickUpTravel) return false;
            sort.Pointer = point;
            if (!LiftSort(sort)) return false;
        }
        sort.Pointer = point;
        Lean(sort);
        PlaceSort(sort);
        NeedsRender = true;
        return true;
    }

    /// <summary>A release: an item picked up lands where it was offered, and a candidate that never was
    /// leaves the press to press.</summary>
    private bool ReleaseSort()
    {
        if (_sort is not { } sort || !ReferenceEquals(sort.Press, _press)) return false;
        _sort = null;
        if (!sort.Active) return false;
        var landed = sort.Landing;
        EndLift(sort);
        landed?.Node.OnDropped(landed.Value.Drop);
        NeedsRender = true;
        return true;
    }

    /// <summary>The system took the pointer: the item goes back.</summary>
    private void CancelPointerSort()
    {
        if (_sort is not { } sort || !ReferenceEquals(sort.Press, _press)) return;
        _sort = null;
        if (sort.Active) EndLift(sort);
    }

    /// <summary>Picks the item up: the press under it presses nothing, the list under it does not scroll, and
    /// a drag surface under it does not drag.</summary>
    private bool LiftSort(SortGesture sort)
    {
        if (LiftCarry(sort, sort.SourceNode.Style)) return true;
        _sort = null;
        return false;
    }

    /// <summary>Whether the pointer whose event is handled carries an item, of a list or of a zone.</summary>
    private bool CarriesItem => _sort is { Active: true } sort && ReferenceEquals(sort.Press, _press)
        || _zone is { Active: true } zone && ReferenceEquals(zone.Press, _press);

    /// <summary>Picks a carried item up, a sortable list's or a drop zone's (#2117): dimmed in its place, its copy to be
    /// recorded by the next frame, in the look of the theme with <paramref name="own"/> laid over it; and the press, the
    /// scroll and the drag under it let go of the pointer. Answers false when the item keeps no lift.</summary>
    private bool LiftCarry(CarryGesture sort, SortableTheme? own)
    {
        if (NodeStates.For<SortLiftState>(sort.Item) is not { } lift) return false;
        lift.Lifted = true;
        lift.Follows = !sort.ByKeyboard;
        lift.Copy = null;
        // The look of the list the item was picked up from (#1602), kept for every list of the group it is carried
        // over: the theme's with the list's own laid over it, and the defaults where neither says.
        var look = SortPlacement.Look(_theme.Sortable, own);
        lift.LiftedOpacity = look.LiftedOpacity!.Value;
        lift.CopyOpacity = look.CopyOpacity!.Value;
        lift.CopyShadow = _theme.Elevation(look.CopyElevation!.Value);
        lift.MaxLean = look.MaxLean!.Value;
        sort.Lift = lift;
        sort.Active = true;
        sort.JustLifted = !sort.ByKeyboard;
        sort.MovedAtMs = sort.TiltFromMs = _lastTimeMs;
        sort.TiltFromX = sort.Pointer.X;
        NeedsRender = true;
        // The item lifted: the sort takes the pointer, from a recognizer waiting under it too (#1563), and from all the
        // press armed beside it: a finger's hold that lifted the item asks for no menu (#1531), and the table it stands in
        // does not pan under it (#2755). An item the keyboard lifts takes no pointer, and ends what a press armed as well.
        if (sort.ByKeyboard) EndArmedPress(sort.Kind);
        else
        {
            TakePress(BuiltInGestureKind.Sort, sort.Kind);
            // The pointer carries the item and hovers nothing: the tooltip its hover had opened stood in the item's way (#2834).
            PointerLeave(_press.Id);
        }
        return true;
    }

    /// <summary>The item is put down: dimmed no more, its copy gone, and the list it was over told it left.</summary>
    private void EndLift(SortGesture sort)
    {
        if (sort.Lift is { } lift)
        {
            lift.Lifted = false;
            lift.Copy = null;
        }
        sort.Landing?.Node.OnHovered?.Invoke(null);
        sort.Landing = null;
        NeedsRender = true;
    }

    /// <summary>How far the copy leans: from the pointer's travel across since the last frame that measured it,
    /// over the time between them. Moves between two frames add up, so the speed is the frames', which is the
    /// only clock the host has. Nothing leans when the person asked for less motion.</summary>
    private void Lean(CarryGesture sort)
    {
        sort.MovedAtMs = _lastTimeMs;
        if (_settings.ReducedMotion || _lastTimeMs <= sort.TiltFromMs) return;
        if (SortPlacement.Tilt(sort.Pointer.X - sort.TiltFromX, (float)(_lastTimeMs - sort.TiltFromMs),
                sort.Lift?.MaxLean ?? SortPlacement.TiltMax) is { } angle)
            sort.Lean = angle;
        sort.TiltFromX = sort.Pointer.X;
        sort.TiltFromMs = _lastTimeMs;
    }

    /// <summary>
    /// Where the item would land under the pointer, offered to the list's guard once per place, and reported to
    /// the lists while it changes: the one it leaves hears null, the one it is over hears the place.
    /// </summary>
    private void PlaceSort(SortGesture sort)
    {
        var regions = _lastFrame?.SortRegions ?? Array.Empty<SortRegion>();
        var target = HolderUnder(regions, sort);
        (Element List, Sortable Node, SortDrop Drop)? next = null;
        if (target >= 0)
        {
            var list = (Sortable)regions[target].Node;
            var at = regions[target].Element;
            var horizontal = list.Axis == DragAxis.Horizontal;
            // The depth the pointer asks for, from its travel across since it picked the item up (#1594).
            var travelled = horizontal ? sort.Pointer.Y - sort.Start.Y : sort.Pointer.X - sort.Start.X;
            var wants = SortPlacement.Wanted(DepthOf(sort.ItemNode), travelled, list.Indent);
            var (index, into) = SpotIn(regions, target, sort, sort.Pointer);
            var before = index > 0 ? _sortIds[index - 1] : null;
            var here = index < _sortIds.Count ? _sortIds[index] : null;
            if (sort.Asked is not { } asked || !ReferenceEquals(asked.List, at) || asked.Id != list.Id || asked.Index != index
                || asked.Into != into || asked.Before != before || asked.At != here || asked.Wants != wants)
                sort.Asked = (at, list.Id, index, into, before, here, wants, FirstAccepted(sort, list, index, into, wants));
            if (sort.Asked.Value.Drop is { } drop) next = (at, list, drop);
        }
        Report(sort, next);
    }

    /// <summary>Tells the lists where the item is now: the one it leaves hears null, the one it lands in hears
    /// the place when it changed.</summary>
    private static void Report(SortGesture sort, (Element List, Sortable Node, SortDrop Drop)? next)
    {
        var was = sort.Landing;
        if (was is { } before && (next is not { } after || !ReferenceEquals(after.List, before.List)))
            before.Node.OnHovered?.Invoke(null);
        if (next is { } now && (was is not { } then || !ReferenceEquals(then.List, now.List) || !Same(then.Drop, now.Drop)))
            now.Node.OnHovered?.Invoke(now.Drop);
        sort.Landing = next;
    }

    /// <summary>
    /// The list or the zone under the pointer of a carry that takes its item (<see cref="CarryGesture.Takes"/>), as an index
    /// into <paramref name="regions"/>, or -1: what a press there would reach (#2834), the deepest and topmost first
    /// (<see cref="HoldersAt"/>). The carried item is dimmed where it stood and stands over nothing, nor is a holder inside it
    /// one it may be put in: its subtree takes no part.
    /// </summary>
    private int HolderUnder(IReadOnlyList<SortRegion> regions, CarryGesture carry)
    {
        if (_lastFrame is not { PointerTargets: { Count: > 0 } targets }) return -1;
        foreach (var index in HoldersAt(targets, carry.Pointer, through: carry.Item))
            if (Taker(regions, targets[index].Element, carry) is >= 0 and var taker) return taker;
        return -1;
    }

    /// <summary>The region of the holder at <paramref name="element"/>, as an index into <paramref name="regions"/>, or -1
    /// where it does not take the item of <paramref name="carry"/>.</summary>
    private static int Taker(IReadOnlyList<SortRegion> regions, Element? element, CarryGesture carry)
    {
        for (var i = regions.Count - 1; i >= 0; i--)
            if (ReferenceEquals(regions[i].Element, element) && carry.Takes(regions[i])) return i;
        return -1;
    }

    /// <summary>Where the item lands in the <paramref name="list"/>th region, by the arithmetic every realizer
    /// shares: this reads the other items' boxes along the list's axis and hands them over, leaving them in the reused
    /// lists for <see cref="FirstAccepted"/>. The index it lands at, and the item it lands inside or -1.</summary>
    private (int Index, int Into) SpotIn(IReadOnlyList<SortRegion> regions, int list, SortGesture sort, Point point)
    {
        var node = (Sortable)regions[list].Node;
        var horizontal = node.Axis == DragAxis.Horizontal;
        ItemsOf(regions, list, sort.Item);
        return SortPlacement.Place(_sortStarts, _sortExtents, horizontal ? point.X : point.Y, node.Nests);
    }

    /// <summary>
    /// The first drop a spot may mean that the list's guard accepts, or null when it refuses them all: the spot itself,
    /// or in a list with depths, at a spot between two items, one for each depth <see cref="SortPlacement.Depths"/>
    /// gives from the one <paramref name="wants"/> (#1594). Reads the items <see cref="ItemsOf"/> left in the reused
    /// lists.
    /// </summary>
    private SortDrop? FirstAccepted(SortGesture sort, Sortable list, int index, int into, int wants)
    {
        if (into >= 0 || !SortPlacement.HasDepths(list.Indent))
        {
            var drop = PlaceDrop(sort, list, index, into, null);
            return list.Accepts?.Invoke(drop) != false ? drop : null;
        }
        foreach (var depth in SortPlacement.Depths(wants, Above(index), Below(index)))
        {
            var drop = PlaceDrop(sort, list, index, -1, depth);
            if (list.Accepts?.Invoke(drop) != false) return drop;
        }
        return null;
    }

    /// <summary>The depth of the item before <paramref name="index"/> among those <see cref="ItemsOf"/> left, and of the
    /// item at it: null past either end.</summary>
    private int? Above(int index) => index > 0 ? _sortDepths[index - 1] : null;
    private int? Below(int index) => index < _sortDepths.Count ? _sortDepths[index] : null;

    /// <summary>The drop a place means, its item inside named from the ids <see cref="ItemsOf"/> left in order.</summary>
    private SortDrop PlaceDrop(SortGesture sort, Sortable list, int index, int into, int? depth) =>
        new(sort.ItemNode.Id, sort.SourceNode.Id, list.Id, index)
        {
            Into = into >= 0 && into < _sortIds.Count ? _sortIds[into] : null,
            Depth = depth,
        };

    /// <summary>
    /// The <paramref name="list"/>th region's own items a carried one is placed among, into the reused lists: their
    /// starts and extents along its axis, their ids and their depths, in order. The carried one is left out, and in a
    /// list whose items have depths the deeper items right after it too, its subtree, which it carries (#1594; the web's
    /// <c>othersOf</c>). An item of a list nested inside it (a tree's children) belongs to that list, not this one.
    /// </summary>
    private void ItemsOf(IReadOnlyList<SortRegion> regions, int list, Element carried)
    {
        _sortStarts.Clear();
        _sortExtents.Clear();
        _sortIds.Clear();
        _sortDepths.Clear();
        _sortNested.Clear();
        var owner = regions[list].Element;
        var node = (Sortable)regions[list].Node;
        var horizontal = node.Axis == DragAxis.Horizontal;
        int? carries = null;
        for (var i = list + 1; i < regions.Count; i++)
        {
            var at = regions[i].Element;
            if (!IsUnder(at, owner) || InsideAny(at, _sortNested)) continue;
            if (regions[i].Node is Sortable)
            {
                _sortNested.Add(at);
                continue;
            }
            if (regions[i].Node is not SortableItem item) continue;
            if (ReferenceEquals(at, carried))
            {
                if (SortPlacement.HasDepths(node.Indent)) carries = DepthOf(item);
                continue;
            }
            if (carries is { } depth && DepthOf(item) > depth) continue;
            carries = null;
            var box = regions[i].Bounds;
            _sortStarts.Add(horizontal ? box.X : box.Y);
            _sortExtents.Add(horizontal ? box.Width : box.Height);
            _sortIds.Add(item.Id);
            _sortDepths.Add(DepthOf(item));
        }
    }

    /// <summary>An item's depth as the web reads it: one below 0 is the top, as its lowering writes nothing for it.</summary>
    private static int DepthOf(SortableItem item) => Math.Max(0, item.Depth);

    private static bool InsideAny(Element at, List<Element> lists)
    {
        for (var i = 0; i < lists.Count; i++)
        {
            if (IsUnder(at, lists[i])) return true;
        }
        return false;
    }

    /// <summary>The list an item belongs to: the nearest one above it, which in tree order is the last list
    /// before it that holds it. -1 for an item no list holds.</summary>
    private static int ListOf(IReadOnlyList<SortRegion> regions, int item)
    {
        for (var i = item - 1; i >= 0; i--)
        {
            if (regions[i].Node is Sortable && IsUnder(regions[item].Element, regions[i].Element)) return i;
        }
        return -1;
    }

    private static bool Same(SortDrop a, SortDrop b) =>
        a.To == b.To && a.Index == b.Index && a.Into == b.Into && a.Depth == b.Depth;

    /// <summary>Whether a press lands in something that takes the pointer itself: a field, a code surface or a
    /// spreadsheet inside an item is pressed, not carried.</summary>
    private bool OverField(Point point)
    {
        if (_lastFrame is not { } frame) return false;
        var fields = frame.TextRegions;
        for (var i = 0; i < fields.Count; i++)
        {
            if (Covers(fields, i, fields[i].Bounds, point)) return true;
        }
        var codes = frame.CodeRegions;
        for (var i = 0; i < codes.Count; i++)
        {
            if (Covers(codes, i, codes[i].Bounds, point)) return true;
        }
        var sheets = frame.SheetRegions;
        for (var i = 0; i < sheets.Count; i++)
        {
            if (Covers(sheets, i, sheets[i].Bounds, point)) return true;
        }
        return false;
    }

    // ---- the frame --------------------------------------------------------------------------------------------

    /// <summary>
    /// Before a frame is realized: a finger's hold is counted and picks the item up once it is long enough;
    /// the copy's lean eases toward what the pointer asks, and stands up again once the pointer stopped; and
    /// the scroll view under the pointer scrolls near its edge. Answers whether it scrolled, so the place is
    /// computed again over the frame that shows what the scroll brought in.
    /// </summary>
    private bool TickSort(double timeMs)
    {
        if (_sort is not { Press: { } press } sort) return false;
        using var turn = Follow(press);
        if (!sort.Active)
        {
            if (sort.Kind != PointerKind.Touch) return false;
            sort.PressedAtMs ??= timeMs;
            if (timeMs - sort.PressedAtMs < SortPlacement.HoldMs || !LiftSort(sort)) return false;
            PlaceSort(sort);
        }

        var elapsed = EaseLean(sort, timeMs);
        return ScrollUnder(sort, sort.Landing?.List, elapsed);
    }

    /// <summary>The copy's lean eased toward what the pointer asks, and stood up again once the pointer stopped. Answers
    /// the time since the last frame that eased it.</summary>
    private float EaseLean(CarryGesture sort, double timeMs)
    {
        var elapsed = sort.TickedAtMs is { } last ? MathF.Max(0, (float)(timeMs - last)) : 0;
        sort.TickedAtMs = timeMs;
        var lean = _settings.ReducedMotion || timeMs - sort.MovedAtMs > SortPlacement.TiltRestMs ? 0 : sort.Lean;
        // The web eases each change of the lean over a tenth of a second; a decay of a twentieth reaches as far.
        sort.Angle += (lean - sort.Angle) * (1 - MathF.Exp(-elapsed / 50f));
        if (MathF.Abs(lean - sort.Angle) < 0.05f) sort.Angle = lean;
        return elapsed;
    }

    /// <summary>The scroll view under the pointer of a carry scrolls near its edge, by <see cref="SortPlacement.EdgeScroll"/>
    /// a frame, counted in frames of a sixtieth of a second so a faster display does not scroll faster: the one nearest the
    /// list or the zone the item would land in (<paramref name="landing"/>), or that lies there under a header or a button
    /// drawn over it. Past the edge of every one, the one under the pointer that scrolls such a list or zone; and past the
    /// edge of the one the item came from, that one's, which the page around it does not take the place of.</summary>
    private bool ScrollUnder(CarryGesture carry, Element? landing, float elapsedMs)
    {
        var layer = landing is null ? LayerSeen(carry) : null;
        var near = (landing ?? TakerBehind(carry, layer)) is { } over
            ? NearEdge(ViewOf(over), carry.Pointer)
            : NearEdge(ViewUnder(carry, layer), carry.Pointer) ?? NearEdge(ViewOf(carry.Source), carry.Pointer);
        if (near is not var (region, step)) return false;
        var frames = elapsedMs <= 0 ? 1 : Math.Clamp(elapsedMs / (1000f / 60f), 0, 4);
        var offset = ScrollOffsetOf(region.Element);
        return _scrolls.ScrollTo(region.Element, offset + step * frames, region.MaxOffset);
    }

    /// <summary>How far <paramref name="view"/> goes a frame, or null where the pointer is not near its edge.</summary>
    private static (ScrollRegion Region, float Step)? NearEdge(ScrollRegion? view, Point pointer)
    {
        if (view is not { } region) return null;
        var box = region.Bounds;
        var step = region.Axis == ScrollAxis.Horizontal
            ? SortPlacement.EdgeScroll(pointer.X, box.Left, box.Right)
            : SortPlacement.EdgeScroll(pointer.Y, box.Top, box.Bottom);
        return step == 0 ? null : (region, step);
    }

    /// <summary>The scroll view nearest a list or a zone, of those with more than they show.</summary>
    private ScrollRegion? ViewOf(Element over)
    {
        var scrolls = _lastFrame?.ScrollRegions ?? [];
        for (var i = scrolls.Count - 1; i >= 0; i--)
            if (scrolls[i].MaxOffset > 0 && Scrolls(scrolls[i].Element, over)) return scrolls[i];
        return null;
    }

    /// <summary>The layer the person sees under the pointer of a carry, the overlay what they see there is drawn in, or null
    /// for the page. What the carried item holds is aside.</summary>
    private Element? LayerSeen(CarryGesture carry)
    {
        var targets = _lastFrame?.PointerTargets ?? [];
        Element? front = null;
        foreach (var index in TargetsAt(targets, carry.Pointer, through: carry.Item))
            if (targets[index] is { Solid: true, Scrim: false, Element: { } at }) front = at;
        return LayerOf(front);
    }

    /// <summary>The list or the zone which may take the item under the pointer of a carry, behind what covers it there in
    /// <paramref name="layer"/>: a header drawn over a week, or a button over a board's column. It is found as what takes a
    /// drop is (<see cref="HoldersAt"/>), but a drop does not reach it, and its scroll view is the one the item is held at the
    /// edge of (web twin: <c>takerBehind</c>).</summary>
    private Element? TakerBehind(CarryGesture carry, Element? layer)
    {
        if (_lastFrame is not { PointerTargets: { Count: > 0 } targets } frame) return null;
        foreach (var index in HoldersAt(targets, carry.Pointer, through: carry.Item, behind: true))
            if (targets[index].Element is { } holder && ReferenceEquals(LayerOf(holder), layer)
                && Taker(frame.SortRegions, holder, carry) >= 0)
                return holder;
        return null;
    }

    /// <summary>The topmost scroll view under the pointer in <paramref name="layer"/> that scrolls a list or a zone which may
    /// take the item, where none lies at the pointer: one behind a dialog is not, and one of notes beside a board is not
    /// either. None where the item's own view is inside the one found, since the page around a list is near its edge wherever
    /// the list is; and what the carried item holds is aside (web twin: <c>scrollerUnder</c>).</summary>
    private ScrollRegion? ViewUnder(CarryGesture carry, Element? layer)
    {
        var holders = _lastFrame?.SortRegions ?? [];
        var scrolls = _lastFrame?.ScrollRegions ?? [];
        for (var i = scrolls.Count - 1; i >= 0; i--)
        {
            var view = scrolls[i].Element;
            if (scrolls[i].MaxOffset > 0 && Covers(scrolls, i, scrolls[i].Bounds, carry.Pointer, through: carry.Item)
                && ReferenceEquals(LayerOf(view), layer) && !IsUnder(view, carry.Item) && ScrollsATaker(view))
                return ViewOf(carry.Source) is { } own && IsUnder(own.Element, view) ? null : scrolls[i];
        }
        return null;

        bool ScrollsATaker(Element view)
        {
            for (var i = 0; i < holders.Count; i++)
                if (carry.Takes(holders[i]) && Scrolls(view, holders[i].Element)) return true;
            return false;
        }
    }

    /// <summary>The overlay an element is drawn in, or null for one of the page.</summary>
    private static Element? LayerOf(Element? element)
    {
        while (element is not (null or NodeElement { Configuration: Overlay })) element = element.Parent;
        return element;
    }

    /// <summary>Whether a scroll view scrolls a list: one around it, or the list's own child, the element the
    /// web marks as the list, which scrolls it as <c>dom/carry.ts</c> finds the scroller at or above it for <c>dom/sortable.ts</c>.</summary>
    private static bool Scrolls(Element scroll, Element list) =>
        ReferenceEquals(scroll.Parent, list) || IsUnder(list, scroll);

    /// <summary>After a frame is realized: the place again when the scroll moved the items, the copy over
    /// everything the frame drew, and a keyboard's dropped item given back its focus.</summary>
    private void PaintSort(DisplayListBuilder builder, bool scrolled)
    {
        if (_sortRefocus is { } id)
        {
            _sortRefocus = null;
            RefocusSorted(id);
        }
        if (_sort is not { Active: true, ByKeyboard: false } sort) return;
        if (scrolled || sort.JustLifted) PlaceSort(sort);
        sort.JustLifted = false;
        PaintCopy(builder, sort);
    }

    /// <summary>The copy of a carried item over everything the frame drew, where the pointer takes it, leaning.</summary>
    private void PaintCopy(DisplayListBuilder builder, CarryGesture sort)
    {
        if (sort.Lift is not { Copy: { } copy } lift) return;
        var dx = (sort.Pointer.X - sort.Start.X) * RenderScale;
        var dy = (sort.Pointer.Y - sort.Start.Y) * RenderScale;
        var center = lift.Center;
        var offset = sort.Angle == 0
            ? Matrix2D.Translation(dx, dy)
            : Matrix2D.Translation(-center.X, -center.Y) * Matrix2D.Rotation(sort.Angle * MathF.PI / 180f)
                * Matrix2D.Translation(center.X + dx, center.Y + dy);
        builder.PushLayer(lift.CopyOpacity);
        builder.DrawPicture(copy, offset);
        builder.PopLayer();
    }

    /// <summary>Whether the carried item still needs frames of its own: the scroll under it is moving, or the
    /// copy is still leaning.</summary>
    private bool SortWantsFrames(bool scrolled) =>
        _sort is { Active: true, ByKeyboard: false } sort && (scrolled || sort.Angle != 0
            || (sort.Lean != 0 && _lastTimeMs - sort.MovedAtMs <= SortPlacement.TiltRestMs));

    /// <summary>When a finger's hold is due, for a frame then even if nothing else asks for one.</summary>
    private double? SortDueMs() =>
        _sort is { Active: false, ByKeyboard: false, Kind: PointerKind.Touch, PressedAtMs: { } pressedAt }
            ? pressedAt + SortPlacement.HoldMs
            : null;

    // ---- the keyboard -----------------------------------------------------------------------------------------

    /// <summary>
    /// A key while an item is carried: the arrows, Space, Enter, Escape and Tab of a keyboard's carry, and
    /// Escape of a pointer's, which is the carry's alone. Answers whether the key was the carry's.
    /// </summary>
    private bool SortKey(string key)
    {
        if (_sort is not { Active: true } sort) return false;
        if (!sort.ByKeyboard)
        {
            if (key != "Escape") return false;
            _sort = null;
            EndLift(sort);
            return true;
        }
        if (sort.KeyList is not { } at) return false;
        var vertical = at.Node.Axis != DragAxis.Horizontal;
        if (key == (vertical ? "ArrowDown" : "ArrowRight")) StepKeyed(sort, at.List, at.Node, 1);
        else if (key == (vertical ? "ArrowUp" : "ArrowLeft")) StepKeyed(sort, at.List, at.Node, -1);
        else if (key == (vertical ? "ArrowRight" : "ArrowDown") || key == (vertical ? "ArrowLeft" : "ArrowUp"))
        {
            var step = key == (vertical ? "ArrowRight" : "ArrowDown") ? 1 : -1;
            if (!StepDepthKeyed(sort, at.List, at.Node, step) && Neighbour(sort, at.List, step) is { } next)
                MoveKeyed(sort, next.List, next.Node, sort.KeyIndex);
        }
        else if (key is " " or "Space" or "Enter") DropKeyed(sort);
        else if (key == "Escape") CancelSort(sort);
        else if (key == "Tab")
        {
            // The focus is leaving: the item goes back, and Tab goes on.
            CancelSort(sort);
            return false;
        }
        else return false;
        NeedsRender = true;
        return true;
    }

    /// <summary>Space on the focused item, or inside it, or on a composite whose active item it is (a tree's
    /// stop, #1533), picks it up for the keyboard, when its list takes sorting. Answers whether it did.</summary>
    private bool CarryByKeyboard()
    {
        if (_sort is not null || _focusedAt is not { } stop || _textAt is not null
            || _lastFrame is not { SortRegions: { Count: > 0 } regions }) return false;
        // A composite keeps the focus on its one stop and names its active item: the item is that one.
        var focused = ActiveItemOf(stop) ?? stop;
        for (var i = regions.Count - 1; i >= 0; i--)
        {
            if (regions[i].Node is not SortableItem item) continue;
            var at = regions[i].Element;
            if (!ReferenceEquals(at, focused) && !IsUnder(focused, at)) continue;
            var list = ListOf(regions, i);
            if (!item.Enabled || list < 0 || regions[list].Node is not Sortable { Enabled: true } sortable) return false;
            var sort = new SortGesture(at, item, regions[list].Element, sortable)
            {
                Name = NameOf(item.Name, regions[i].Layout),
            };
            if (!LiftSort(sort)) return false;
            _sort = sort;
            sort.KeyList = (regions[list].Element, sortable);
            sort.KeyIndex = IndexIn(regions, list, at);
            sort.KeyWants = DepthOf(item);
            // Its own place, which no guard is asked about: in a list with depths its own depth is always one the place
            // allows (#1594).
            CountIn(regions[list].Element, at);
            var picked = PlaceDrop(sort, sortable, sort.KeyIndex, -1, SortPlacement.HasDepths(sortable.Indent)
                ? SortPlacement.Depths(DepthOf(item), Above(sort.KeyIndex), Below(sort.KeyIndex))[0]
                : null);
            sort.KeyDepth = picked.Depth;
            Report(sort, (regions[list].Element, sortable, picked));
            SayPlace(sort, regions[list].Element, sortable, picked, words => words.PickedUp, words => words.PickedUp);
            return true;
        }
        return false;
    }

    /// <summary>One place along the list, through the places inside the items when the list nests, by the
    /// arithmetic the web runs too (<see cref="SortPlacement.KeyStep"/>), passing over the places the list
    /// refuses, as a pointer passes over them. At the end the item keeps the place it holds.</summary>
    private void StepKeyed(SortGesture sort, Element list, Sortable node, int step)
    {
        var others = CountIn(list, sort.Item);
        var index = sort.KeyIndex;
        var into = sort.KeyInto;
        while (true)
        {
            var (nextIndex, nextInto) = SortPlacement.KeyStep(index, into, step, others, node.Nests);
            if (nextIndex == index && nextInto == into) break;
            index = nextIndex;
            into = nextInto;
            if (OfferKeyed(sort, list, node, index, into, sort.KeyWants) is not null) break;
        }
        MoveKeyed(sort, list, node, index, into);
    }

    /// <summary>The drop a keyboard's spot means, offered to the list's guard: in a list with depths, at a spot between
    /// items, each depth from the one <paramref name="wants"/> (#1594). Null when the list refuses them all.</summary>
    private SortDrop? OfferKeyed(SortGesture sort, Element list, Sortable node, int index, int into, int wants)
    {
        CountIn(list, sort.Item);
        return FirstAccepted(sort, node, index, into, wants);
    }

    /// <summary>The place a key asks for, kept inside the list and offered to its guard; a place it refuses
    /// leaves the item where it is.</summary>
    private void MoveKeyed(SortGesture sort, Element list, Sortable node, int index, int into = -1, int? wants = null)
    {
        var count = CountIn(list, sort.Item) + 1;
        var place = SortPlacement.Step(index, 0, count);
        if (OfferKeyed(sort, list, node, place, into, wants ?? sort.KeyWants) is not { } drop)
        {
            if (sort.SourceNode.Announcements is { } words) Say(sort, SortWords.Fill(words.Refused, sort.Name));
            return;
        }
        sort.KeyList = (list, node);
        sort.KeyIndex = place;
        sort.KeyInto = drop.Into is null ? -1 : into;
        sort.KeyDepth = drop.Depth;
        Report(sort, (list, node, drop));
        SayPlace(sort, list, node, drop, words => words.Moved, words => words.MovedInto);
    }

    /// <summary>
    /// One depth deeper or shallower at the place a keyboard's carry holds, in a list whose items have depths, by the
    /// arithmetic the web runs too (<see cref="SortPlacement.KeyDepth"/>), passing over the depths the list refuses
    /// (#1594). Answers whether the place offered a depth that way: the cross arrow moves to the neighbouring list only
    /// when it offered none.
    /// </summary>
    private bool StepDepthKeyed(SortGesture sort, Element list, Sortable node, int step)
    {
        if (sort.KeyDepth is not { } depth || sort.KeyInto >= 0) return false;
        CountIn(list, sort.Item);
        var above = Above(sort.KeyIndex);
        var below = Below(sort.KeyIndex);
        var next = depth;
        while (true)
        {
            var further = SortPlacement.KeyDepth(next, step, above, below);
            if (further == next) break;
            next = further;
            if (node.Accepts?.Invoke(PlaceDrop(sort, node, sort.KeyIndex, -1, next)) == false) continue;
            sort.KeyWants = next;
            MoveKeyed(sort, list, node, sort.KeyIndex, -1, next);
            return true;
        }
        if (next == depth) return false;
        if (sort.SourceNode.Announcements is { } words) Say(sort, SortWords.Fill(words.Refused, sort.Name));
        return true;
    }

    private void DropKeyed(SortGesture sort)
    {
        var landed = sort.Landing;
        if (landed is { } place) SayPlace(sort, place.List, place.Node, place.Drop, words => words.Dropped, words => words.DroppedInto);
        _sort = null;
        EndLift(sort);
        if (landed is not { } at) return;
        at.Node.OnDropped(at.Drop);
        _sortRefocus = sort.ItemNode.Id;
    }

    private void CancelSort(SortGesture sort)
    {
        _sort = null;
        EndLift(sort);
        if (sort.ByKeyboard && sort.SourceNode.Announcements is { } words)
            Say(sort, SortWords.Fill(words.PutBack, sort.Name));
    }

    // ---- what a reader hears (#1564) --------------------------------------------------------------------------

    /// <summary>What a reader hears for a place of the keyboard's carry, in the words of the list it was picked up
    /// from: <paramref name="at"/>'s text with the item's name, its position from one, the count and the list's
    /// name (in a list with depths, among the items at its depth under the same holder, and the holder's name), or
    /// <paramref name="inside"/>'s with the item it lands inside. A list given no words says nothing.</summary>
    private void SayPlace(SortGesture sort, Element list, Sortable node, SortDrop drop,
        Func<SortAnnouncements, string> at, Func<SortAnnouncements, string> inside)
    {
        if (sort.SourceNode.Announcements is not { } words) return;
        if (drop.Into is { } into)
        {
            Say(sort, SortWords.Fill(inside(words), sort.Name, ItemName(list, into)));
            return;
        }
        var others = CountIn(list, sort.Item);
        var listName = node.Label.Length > 0 ? node.Label : node.Id;
        if (drop.Depth is not { } depth)
        {
            Say(sort, SortWords.Fill(at(words), sort.Name, Number(drop.Index + 1), Number(others + 1), listName));
            return;
        }
        // In a list with depths, among the items at its depth under the same holder, which names the place (#1594).
        var (holder, position, count) = SortPlacement.Siblings(_sortDepths, drop.Index, depth);
        var holderName = holder >= 0 ? ItemName(list, _sortIds[holder]) : listName;
        Say(sort, SortWords.Fill(at(words), sort.Name, Number(position), Number(count), holderName));
    }

    /// <summary>Has the list the carry started in say <paramref name="text"/>: its position keeps the words, and the
    /// next frame records it as a polite live region whose text they are (<c>EmitSortable</c>). One carry, one
    /// voice, as the web's one region, whichever list of the group the item is in; the words stay after the drop,
    /// so a step said inside the region's quiet window is still owed, and Android reads them from the node after
    /// the event.</summary>
    private static void Say(CarryGesture sort, string text)
    {
        if (NodeStates.For<LiveRegionState>(sort.Source) is { } region) region.Words = text;
    }

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>What a reader hears an item called: the name it was given for the steps (#1538), or the labels of
    /// what its subtree says, in reading order, as the web takes an item's accessible name or its text.</summary>
    private string NameOf(string given, LayoutNode item)
    {
        if (given.Length > 0) return given;
        _sortNames.Clear();
        SemanticsTree.CollectChildren(item, _sortNames);
        var name = new StringBuilder();
        foreach (var said in _sortNames)
        {
            var label = said.Label.Trim();
            if (label.Length == 0) continue;
            if (name.Length > 0) name.Append(' ');
            name.Append(label);
        }
        return name.ToString();
    }

    /// <summary>The name of the item of <paramref name="list"/> whose id is <paramref name="id"/>: the one a place
    /// lands inside.</summary>
    private string ItemName(Element list, string id)
    {
        if (_lastFrame is not { } frame) return id;
        var regions = frame.SortRegions;
        for (var i = 0; i < regions.Count; i++)
        {
            if (regions[i].Node is SortableItem item && item.Id == id && IsUnder(regions[i].Element, list))
                return NameOf(item.Name, regions[i].Layout);
        }
        return id;
    }

    /// <summary>The list before or after <paramref name="list"/> among those the item may be carried to: its
    /// group's, in tree order, or its own list alone.</summary>
    private (Element List, Sortable Node)? Neighbour(SortGesture sort, Element list, int step)
    {
        var group = sort.SourceNode.Group;
        if (group.Length == 0 || _lastFrame is not { } frame) return null;
        var regions = frame.SortRegions;
        var lists = new List<(Element, Sortable)>();
        var current = -1;
        for (var i = 0; i < regions.Count; i++)
        {
            if (regions[i].Node is not Sortable { Enabled: true } node || node.Group != group) continue;
            var at = regions[i].Element;
            if (ReferenceEquals(at, sort.Item) || IsUnder(at, sort.Item)) continue;
            if (ReferenceEquals(at, list)) current = lists.Count;
            lists.Add((at, node));
        }
        var next = current + step;
        return current < 0 || next < 0 || next >= lists.Count ? null : lists[next];
    }

    /// <summary>How many items the list holds, the carried one left out.</summary>
    private int CountIn(Element list, Element carried)
    {
        if (_lastFrame is not { } frame) return 0;
        var regions = frame.SortRegions;
        for (var i = 0; i < regions.Count; i++)
        {
            if (!ReferenceEquals(regions[i].Element, list)) continue;
            ItemsOf(regions, i, carried);
            return _sortIds.Count;
        }
        return 0;
    }

    /// <summary>The place the item stands at among its list's own items.</summary>
    private int IndexIn(IReadOnlyList<SortRegion> regions, int list, Element item)
    {
        var owner = regions[list].Element;
        var index = 0;
        _sortNested.Clear();
        for (var i = list + 1; i < regions.Count; i++)
        {
            var at = regions[i].Element;
            if (!IsUnder(at, owner) || InsideAny(at, _sortNested)) continue;
            if (regions[i].Node is Sortable)
            {
                _sortNested.Add(at);
                continue;
            }
            if (ReferenceEquals(at, item)) return index;
            index++;
        }
        return index;
    }

    /// <summary>The item the keyboard dropped, where the app built it: the focus goes to the first stop inside
    /// it, as the web moves it there, so the next arrow carries on from the same item.</summary>
    private void RefocusSorted(string id)
    {
        if (_lastFrame is not { } frame) return;
        var regions = frame.SortRegions;
        for (var i = 0; i < regions.Count; i++)
        {
            if (regions[i].Node is not SortableItem item || item.Id != id) continue;
            FocusInside(frame, regions[i].Element);
            return;
        }
    }

    /// <summary>The focus on the first stop at or inside <paramref name="element"/>, shown.</summary>
    private void FocusInside(RealizeResult frame, Element element)
    {
        var stops = frame.FocusStops;
        for (var s = 0; s < stops.Count; s++)
        {
            if (!ReferenceEquals(stops[s].Element, element) && !IsUnder(stops[s].Element, element)) continue;
            FocusOn(stops[s]);
            _focused = stops[s].Pressable;
            _focusVisible = true;
            NeedsRender = true;
            return;
        }
    }
}
