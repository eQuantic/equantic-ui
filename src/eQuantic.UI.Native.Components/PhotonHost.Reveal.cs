using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// Brings a node into view when its component asks the node's key to (<see cref="GlobalKey.EnsureVisible"/>, #676): every
/// scroll view around it moves, the innermost first. Where each one goes is the vocabulary's (<see cref="ScrollReveal"/>),
/// which the browser runs too. This reads where the frame drew the node, takes what is pinned out of the room, and moves
/// the views.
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
        var moves = false;
        for (var i = 0; i < requests.Count; i++) moves |= BringIntoView(requests[i]);
        return moves;
    }

    private bool BringIntoView(RevealRequest request)
    {
        var keyed = _lastFrame!.KeyedNodes;
        for (var i = 0; i < keyed.Count; i++)
        {
            if (!ReferenceEquals(keyed[i].Key, request.Key)) continue;
            var node = keyed[i].Node;
            var (laid, toScreen) = Laid(keyed, i, keyed[i].Bounds, node.Bounds with { X = 0, Y = 0 });
            return node.Element is { } at && BringIntoView(node, at, laid, toScreen, request);
        }
        return false;
    }

    /// <summary>
    /// Moves every scroll view around <paramref name="at"/> that has somewhere to go. The views glide together, so the box
    /// is carried by hand from each one to the one around it: moved by what the view will scroll, and cut to what the view
    /// will show, since a node taller than its view cannot bring the page past it.
    /// </summary>
    private bool BringIntoView(LayoutNode node, Element at, Rect box, Matrix2D? toScreen, RevealRequest request)
    {
        var moves = false;
        var next = Around(_lastFrame!, at, int.MaxValue);
        while (next is var (regions, i))
        {
            var region = regions[i];
            next = Around(_lastFrame!, at, region.Element.Depth);
            var (own, room) = InScrollSpace(regions, i, box, toScreen);
            var current = Math.Clamp(ScrollOffsetOf(region.Element), 0, region.MaxOffset);
            var since = region.Drawn - current;
            var offset = current;
            if (region.Axis == ScrollAxis.Horizontal)
            {
                own = own with { X = own.X + since };
                offset += ScrollReveal.Distance(own.X, own.X + own.Width, room.X, room.X + room.Width, request.Horizontal);
            }
            else
            {
                own = own with { Y = own.Y + since };
                var top = room.Y + PinnedHeaders.Over(node, region.Element);
                // The outermost view that moves down is the page, which what floats over the window covers.
                if (!MovesDownAround(at, region.Element.Depth)) top = MathF.Max(top, PinnedHeaders.FloatingOver(node));
                offset += ScrollReveal.Distance(own.Y, own.Y + own.Height, top, room.Y + room.Height, request.Vertical);
            }

            offset = Math.Clamp(offset, 0, region.MaxOffset);
            // Sent there though it stands there: an earlier ask's glide would carry the node away.
            moves |= request.Animated
                ? _scrolls.GlideTo(region.Element, offset, region.MaxOffset)
                : _scrolls.ScrollTo(region.Element, offset, region.MaxOffset);

            var shift = current - offset;
            box = Shown(region.Axis == ScrollAxis.Horizontal ? own with { X = own.X + shift } : own with { Y = own.Y + shift }, room);
            toScreen = TransformedAt(regions, i)?.Inverse.Invert();
        }
        return moves;
    }

    /// <summary>Whether a view that scrolls down holds <paramref name="at"/> above <paramref name="depth"/> in the tree.</summary>
    private bool MovesDownAround(Element at, int depth)
    {
        while (Around(_lastFrame!, at, depth) is var (regions, i))
        {
            if (regions[i].Axis != ScrollAxis.Horizontal) return true;
            depth = regions[i].Element.Depth;
        }
        return false;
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
}
