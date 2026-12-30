using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// Brings a node into view when its component asks the node's key to (<see cref="GlobalKey.EnsureVisible"/>, #676): every
/// scroll view and every table around it moves, the innermost first. Where each one goes is the vocabulary's
/// (<see cref="ScrollReveal"/>), which the browser runs too. This reads where the frame drew the node, takes what is pinned
/// out of the room, and moves the views.
/// </summary>
public sealed partial class PhotonHost
{
    /// <summary>Answers what the components asked for since the last frame, at the end of the one that drew what they
    /// changed. Answers whether a view moves.</summary>
    private bool BringIntoView()
    {
        // A change still to be built, from a hook at the end of this frame say, may add the node or move it: the frame that
        // builds it answers.
        if (_owner.HasDirty) return false;
        var requests = _owner.TakeReveals();
        if (requests.Count == 0) return false;
        // Each ask finds the views where the ones before it leave them, and each view sets off once, for where the last
        // leaves it: sent at every ask, one whose node is in view already ended the glide the ask before it began.
        var sent = new Dictionary<Element, RevealView>();
        for (var i = 0; i < requests.Count; i++) BringIntoView(requests[i], sent);
        var moves = false;
        foreach (var view in sent.Values) moves |= Send(view);
        return moves;
    }

    /// <summary>A view goes where the asks leave it. Sent there though it stands there: an earlier glide would carry the
    /// node away.</summary>
    private bool Send(RevealView view)
    {
        if (view.Table is { } table)
        {
            var (from, to) = (table.Scroll.Offset, new TableOffset(view.Across, view.Down));
            // A table's model knows of reduced motion, and not of a host that glides nothing.
            table.Scroll.GoTo(to, view.Glides && _scrolls.Smooth);
            return from != to;
        }

        var (offset, most) = view.GoesDown ? (view.Down, view.Most.Down) : (view.Across, view.Most.Across);
        return view.Glides
            ? _scrolls.GlideTo(view.Element, (float)offset, (float)most)
            : _scrolls.ScrollTo(view.Element, (float)offset, (float)most);
    }

    private void BringIntoView(RevealRequest request, Dictionary<Element, RevealView> sent)
    {
        var keyed = _lastFrame!.KeyedNodes;
        for (var i = 0; i < keyed.Count; i++)
        {
            if (!ReferenceEquals(keyed[i].Key, request.Key)) continue;
            var node = keyed[i].Node;
            var (laid, toScreen) = Laid(keyed, i, keyed[i].Bounds, node.Bounds with { X = 0, Y = 0 });
            if (node.Element is { } at) BringIntoView(node, at, laid, toScreen, request, sent);
            return;
        }
    }

    /// <summary>
    /// Works out where every view around <paramref name="at"/> goes. The views glide together, so the box is carried by hand
    /// from each one to the one around it: moved by what the view will scroll, and cut to what the view will show, since a
    /// node taller than its view cannot bring the page past it.
    /// </summary>
    private void BringIntoView(LayoutNode node, Element at, Rect box, Matrix2D? toScreen, RevealRequest request,
        Dictionary<Element, RevealView> sent)
    {
        // A header that floats is fixed to the window, and no view above it moves what stands in it.
        var above = PinnedHeaders.FloatingAround(node)?.Element?.Depth ?? -1;
        var next = ViewAround(at, int.MaxValue, above);
        while (next is { } view)
        {
            next = ViewAround(at, view.Element.Depth, above);
            var (own, room) = InScrollSpace(view.Regions, view.Index, view.Bounds, box, toScreen);
            if (view.Table is { } table) room = new Rect(room.X, room.Y, table.Scroll.Viewport.Width, table.Scroll.Viewport.Height);
            // Where the asks before this one leave the view. What it moves is this node's: a table leaves its pinned bands.
            if (sent.TryGetValue(view.Element, out var before))
                view = view with { Across = before.Across, Down = before.Down, Glides = before.Glides };
            // What stands in a pinned header goes no further than the header does.
            var held = view.GoesDown && view.Table is null ? PinnedHeaders.Holding(node, view.Element) : null;
            var stands = view.Moved(own, held);
            var (across, down) = (view.Across, view.Down);
            if (view.GoesAcross)
                across += ScrollReveal.Distance(stands.X, stands.X + stands.Width, room.X + view.Pinned.Width,
                    room.X + room.Width, request.Horizontal);
            if (view.GoesDown)
            {
                var from = own.X - room.X;
                var top = room.Y + (view.Table is null
                    ? PinnedHeaders.Over(node, view.Element, from, from + own.Width) : view.Pinned.Height);
                var bottom = room.Y + room.Height;
                // The outermost view that moves down is the page, which what floats over the window covers.
                if (!MovesDownAround(at, view.Element.Depth, above))
                    (top, bottom) = InTheWindow(view, stands.X + stands.Width / 2, PinnedHeaders.FloatingOver(node), top, bottom);
                var distance = ScrollReveal.Distance(stands.Y, stands.Y + stands.Height, top, bottom, request.Vertical);
                down += held is { } header ? ScrollReveal.UntilPinned(distance, view.TopOf(header), header.Line) : distance;
            }

            across = Math.Clamp(across, 0, view.Most.Across);
            down = Math.Clamp(down, 0, view.Most.Down);
            if (across != view.Across || down != view.Down)
                view = view with { Across = across, Down = down, Glides = request.Animated };
            sent[view.Element] = view;
            box = Shown(view.Moved(own, held), room);
            toScreen = TransformedAt(view.Regions, view.Index)?.Inverse.Invert();
        }
    }

    /// <summary>The innermost view with somewhere to move the node at <paramref name="at"/> that lies between two depths of the
    /// tree, on screen or not: a scroll view, or a table around one of its cells.</summary>
    private RevealView? ViewAround(Element at, int below, int above)
    {
        RevealView? innermost = null;
        if (Around(_lastFrame!, at, below) is var (regions, i) && regions[i].Element.Depth > above)
        {
            var region = regions[i];
            var down = region.Axis != ScrollAxis.Horizontal;
            TableOffset Along(float extent) => down ? new TableOffset(0, extent) : new TableOffset(extent, 0);
            innermost = new RevealView(region.Element, regions, i, region.Bounds, !down, down, Along(region.Drawn),
                Along(region.MaxOffset), default, null).At(Along(Math.Clamp(ScrollOffsetOf(region.Element), 0, region.MaxOffset)));
            above = region.Element.Depth;
        }

        var tables = _lastFrame!.TableRegions;
        for (var t = 0; t < tables.Count; t++)
        {
            var (table, viewport) = (tables[t], tables[t].Viewport);
            var depth = table.Element.Depth;
            if (depth >= below || depth <= above || !IsUnder(at, table.Element)) continue;
            if (CellAround(at, table.Element) is not { } cell) continue;
            var most = viewport.Scroll.Reach;
            var across = cell.Column >= viewport.PinnedColumns && most.Across > 0;
            var down = cell.Row >= viewport.PinnedRows && most.Down > 0;
            if (!across && !down) continue;
            innermost = new RevealView(table.Element, tables, t, table.Bounds, across, down, table.Drawn, most, table.Pinned,
                viewport).At(viewport.Scroll.Offset);
            above = depth;
        }

        return innermost;
    }

    /// <summary>Whether a view that moves <paramref name="at"/> down holds it above <paramref name="depth"/> in the tree.</summary>
    private bool MovesDownAround(Element at, int depth, int above)
    {
        while (ViewAround(at, depth, above) is { } view)
        {
            if (view.GoesDown) return true;
            depth = view.Element.Depth;
        }
        return false;
    }

    /// <summary>
    /// What the window leaves of a room from <paramref name="top"/> to <paramref name="bottom"/>, in the space
    /// <paramref name="view"/> was laid out in and down the node's column of it, <paramref name="x"/>, where the window shows
    /// nothing above <paramref name="y"/>. That cuts the room's start, or its end in a view drawn upside down, and neither in one
    /// on its side, whose down is the window's across.
    /// </summary>
    private (float Top, float Bottom) InTheWindow(RevealView view, float x, float y, float top, float bottom)
    {
        if (TransformedAt(view.Regions, view.Index)?.Inverse.Invert() is not { } drawn) return (MathF.Max(top, y), bottom);
        var start = drawn.Transform(new Point(x, 0)).Y;
        var down = drawn.Transform(new Point(x, 1)).Y - start;
        if (MathF.Abs(down) < 1e-3f) return (top, bottom);
        var cut = (y - start) / down;
        return down > 0 ? (MathF.Max(top, cut), bottom) : (top, MathF.Min(bottom, cut));
    }

    /// <summary>The part of <paramref name="box"/> that <paramref name="room"/> shows, or the edge of the room it stands
    /// past.</summary>
    private static Rect Shown(Rect box, Rect room)
    {
        var left = Math.Clamp(box.X, room.X, room.X + room.Width);
        var top = Math.Clamp(box.Y, room.Y, room.Y + room.Height);
        return new Rect(left, top, Math.Clamp(box.X + box.Width, room.X, room.X + room.Width) - left,
            Math.Clamp(box.Y + box.Height, room.Y, room.Y + room.Height) - top);
    }

    /// <summary>
    /// What can move a node, and where the asks of one frame leave it. Its offsets are doubles, as a table's are: a grid is
    /// longer than a float holds to the point.
    /// </summary>
    /// <param name="Element">The view's position.</param>
    /// <param name="Regions">The list of the frame that keeps it, and its <paramref name="Index"/> there.</param>
    /// <param name="Index">Its place in <paramref name="Regions"/>.</param>
    /// <param name="Bounds">Its box on screen.</param>
    /// <param name="GoesAcross">Whether it moves the node across.</param>
    /// <param name="GoesDown">Whether it moves the node down.</param>
    /// <param name="Drawn">Where it stood when the frame drew it.</param>
    /// <param name="Most">How far it goes.</param>
    /// <param name="Pinned">What a table's pinned columns and rows take of its window.</param>
    /// <param name="Table">The table, or null for a scroll view.</param>
    private readonly record struct RevealView(Element Element, object Regions, int Index, Rect Bounds, bool GoesAcross,
        bool GoesDown, TableOffset Drawn, TableOffset Most, Size Pinned, TableViewport? Table)
    {
        /// <summary>Where it goes, across.</summary>
        public double Across { get; init; }

        /// <summary>Where it goes, down.</summary>
        public double Down { get; init; }

        /// <summary>Whether it glides there.</summary>
        public bool Glides { get; init; }

        public RevealView At(TableOffset offset) => this with { Across = offset.Across, Down = offset.Down };

        /// <summary>Where the top of a header pinned in it stands once the view is where it goes.</summary>
        public float TopOf((float Top, float Line, float Last) header) =>
            ScrollReveal.HeaderTop(header.Top, header.Line, header.Last, (float)(Down - Drawn.Down));

        /// <summary>Where <paramref name="box"/>, as the frame drew it, stands once the view is where it goes, with the pinned
        /// header it is <paramref name="held"/> by where there is one. It stays on an axis the view moves only other nodes
        /// on, as a table does the cells of its pinned bands.</summary>
        public Rect Moved(Rect box, (float Top, float Line, float Last)? held) => box with
        {
            X = GoesAcross ? box.X + (float)(Drawn.Across - Across) : box.X,
            Y = !GoesDown ? box.Y
                : box.Y + (held is { } header ? TopOf(header) - header.Top : (float)(Drawn.Down - Down)),
        };
    }
}
